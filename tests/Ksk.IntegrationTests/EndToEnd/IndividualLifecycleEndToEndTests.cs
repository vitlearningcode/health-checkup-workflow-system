using System.Net;
using System.Net.Http.Json;
using Ksk.IntegrationTests.Infrastructure;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.OpenAmendment;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;

namespace Ksk.IntegrationTests.EndToEnd;

[Collection(IntegrationTestCollection.Name)]
public sealed class IndividualLifecycleEndToEndTests(PostgreSqlWebAppFixture fixture)
{
    private static readonly byte[] PdfMagicBytes = [0x25, 0x50, 0x44, 0x46, 0x2D]; // "%PDF-"

    [Fact]
    public async Task IndividualLifecycle_FromReceptionToConcludeV1_AmendToV2_PdfAndHistory_ShouldSucceed()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");
        using var cashierClient = await fixture.CreateAuthenticatedClientAsync("thungan01");
        using var nurseClient = await fixture.CreateAuthenticatedClientAsync("dieuduong01");
        using var bsNoiClient = await fixture.CreateAuthenticatedClientAsync("bs.noi01");
        using var bsNgoaiClient = await fixture.CreateAuthenticatedClientAsync("bs.ngoai01");
        using var bsLienCkClient = await fixture.CreateAuthenticatedClientAsync("bs.lienck01");
        using var clsClient = await fixture.CreateAuthenticatedClientAsync("cls.khoa01");

        // 1. Receptionist creates patient & registers individual periodic male exam case
        var patient = await IntegrationTestHelpers.CreatePatientAsync(
            receptionistClient,
            "Nguyễn Văn E2E Mẫu 03",
            "MALE");

        var registeredCase = await IntegrationTestHelpers.RegisterIndividualCaseAsync(
            receptionistClient,
            patient.Id,
            IntegrationTestIds.PackagePeriodicMale,
            purposeType: "PERIODIC");
        Assert.Equal("REGISTERED", registeredCase.Status);
        Assert.Equal("UNPAID", registeredCase.BillingStatus);

        // 2. Cashier confirms upfront payment -> unlocks IN_PROGRESS / PAID + receipt
        var payResp = await cashierClient.PostAsJsonAsync(
            "/api/v1/billing/payments",
            new { examCaseId = registeredCase.Id, paymentMethod = "CASH" });
        Assert.Equal(HttpStatusCode.Created, payResp.StatusCode);

        var receipts = await cashierClient.GetFromJsonAsync<List<BillingPaymentDto>>(
            $"/api/v1/billing/payments?examCaseId={registeredCase.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(receipts);
        Assert.Single(receipts);
        Assert.Equal("CONFIRMED", receipts[0].Status);

        var unlockedCase = await receptionistClient.GetFromJsonAsync<ExamCaseDetailDto>(
            $"/api/v1/exam-cases/{registeredCase.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(unlockedCase);
        Assert.Equal("IN_PROGRESS", unlockedCase.Status);
        Assert.Equal("PAID", unlockedCase.BillingStatus);

        // 3. Nurse records vitals -> PostgreSQL computes BMI 68 / 1.7^2 = 23.53
        var vitalsResp = await nurseClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/vitals",
            new
            {
                heightCm = 170m,
                weightKg = 68m,
                systolicBp = 118,
                diastolicBp = 76,
                pulseRate = 72,
                respiratoryRate = 16,
                temperatureC = 36.6m,
                physicalClassification = 1,
                rowVersion = (int?)null
            });
        Assert.Equal(HttpStatusCode.OK, vitalsResp.StatusCode);
        var vitals = await vitalsResp.Content.ReadFromJsonAsync<VitalSignsDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(vitals);
        Assert.Equal(23.53m, vitals.Bmi);

        // 4a. Internal medicine doctor batch-examines all 8 NOI child stations (a..h)
        var noiStationDetails = new List<ClinicalStationDetailDto>();
        foreach (var station in unlockedCase.Stations.Where(s => s.SpecialtyCode.StartsWith("NOI_", StringComparison.Ordinal)))
        {
            var detail = await bsNoiClient.GetFromJsonAsync<ClinicalStationDetailDto>(
                $"/api/v1/exam-cases/{registeredCase.Id}/stations/{station.Id}",
                PostgreSqlWebAppFixture.JsonOptions);
            Assert.NotNull(detail);
            noiStationDetails.Add(detail);
        }

        Assert.Equal(8, noiStationDetails.Count);
        var batchItems = noiStationDetails.Select(d => new
        {
            stationId = d.StationId,
            targetStatus = "COMPLETED",
            specialtyConclusion = "Bình thường",
            specialtyClassification = (short)1,
            observations = IntegrationTestHelpers.BuildNormalObservations(d),
            rowVersion = d.RowVersion
        }).ToList();

        var batchResp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/stations/internal-medicine/batch-examine",
            new { items = batchItems, reason = "Ký gom Nội khoa a-h" });
        Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);

        // 4b. Internal medicine doctor orders 1 non-blocking supplemental ECG
        var suppOrderResp = await bsNoiClient.PostAsJsonAsync(
            "/api/v1/diagnostic-orders/supplemental",
            new
            {
                examCaseId = registeredCase.Id,
                diagnosticServiceId = IntegrationTestIds.DiagnosticEcg,
                isRequired = false,
                reason = "Kiểm tra điện tim bổ sung"
            });
        Assert.Equal(HttpStatusCode.Created, suppOrderResp.StatusCode);
        var suppOrder = await suppOrderResp.Content.ReadFromJsonAsync<DiagnosticOrderDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(suppOrder);
        Assert.Equal("DOCTOR_SUPPLEMENTAL", suppOrder.OrderSource);
        Assert.Equal(120000m, suppOrder.PriceSnapshot);
        Assert.False(suppOrder.IsRequired);

        // 4c. Surgery & Dermatology doctor completes NGOAI and DA_LIEU
        await CompleteStationAsync(bsNgoaiClient, registeredCase, IntegrationTestIds.SpecialtyNgoai, "Bình thường", 1);
        await CompleteStationAsync(bsNgoaiClient, registeredCase, IntegrationTestIds.SpecialtyDaLieu, "Da niêm mạc bình thường", 1);

        // 4d. Eye/ENT/Dental doctor completes TMH (1), RHM (1), and MAT (2)
        await CompleteStationAsync(bsLienCkClient, registeredCase, IntegrationTestIds.SpecialtyTmh, "Tai mũi họng bình thường", 1);
        await CompleteStationAsync(bsLienCkClient, registeredCase, IntegrationTestIds.SpecialtyRhm, "Răng hàm mặt bình thường", 1);
        await CompleteStationAsync(bsLienCkClient, registeredCase, IntegrationTestIds.SpecialtyMat, "Cận thị nhẹ hai mắt", 2);

        // 5. Lab tech enters normal results for 100% mandatory orders; leaves non-required supplemental ECG pending
        var currentCase = await receptionistClient.GetFromJsonAsync<ExamCaseDetailDto>(
            $"/api/v1/exam-cases/{registeredCase.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(currentCase);

        Guid? gluOrderId = null;
        foreach (var orderSummary in currentCase.DiagnosticOrders.Where(o => o.IsRequired))
        {
            var orderDetail = await clsClient.GetFromJsonAsync<DiagnosticOrderDetailDto>(
                $"/api/v1/diagnostic-orders/{orderSummary.Id}",
                PostgreSqlWebAppFixture.JsonOptions);
            Assert.NotNull(orderDetail);

            if (orderDetail.ServiceCode == "CLS_GLU")
            {
                gluOrderId = orderDetail.OrderId;
            }

            object payload = orderDetail.ResultDataType switch
            {
                "NUMERIC" => new
                {
                    resultNumeric = GetNormalNumericValue(orderDetail.ServiceCode),
                    resultText = (string?)null,
                    resultDetailsJson = (string?)null,
                    abnormalFlag = "NORMAL",
                    attachmentUrl = (string?)null,
                    rowVersion = orderDetail.RowVersion
                },
                "PANEL_JSON" => new
                {
                    resultNumeric = (decimal?)null,
                    resultText = "Bình thường",
                    resultDetailsJson = """[{"code":"WBC","value":"6.5","flag":"NORMAL"}]""",
                    abnormalFlag = "NORMAL",
                    attachmentUrl = (string?)null,
                    rowVersion = orderDetail.RowVersion
                },
                _ => new
                {
                    resultNumeric = (decimal?)null,
                    resultText = "Trong giới hạn bình thường",
                    resultDetailsJson = (string?)null,
                    abnormalFlag = "NORMAL",
                    attachmentUrl = (string?)null,
                    rowVersion = orderDetail.RowVersion
                }
            };

            var resResp = await clsClient.PutAsJsonAsync($"/api/v1/diagnostic-orders/{orderDetail.OrderId}/result", payload);
            Assert.Equal(HttpStatusCode.OK, resResp.StatusCode);
        }

        Assert.NotNull(gluOrderId);

        // 6. Verify Guard Check promoted case to READY_FOR_CONCLUSION even with optional ECG unresulted
        var readyCase = await receptionistClient.GetFromJsonAsync<ExamCaseDetailDto>(
            $"/api/v1/exam-cases/{registeredCase.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(readyCase);
        Assert.Equal("READY_FOR_CONCLUSION", readyCase.Status);

        // 7. Concluding doctor reviews case -> suggested classification is 2 (from MAT)
        var reviewV1 = await bsNoiClient.GetFromJsonAsync<ExamCaseConclusionReviewDto>(
            $"/api/v1/exam-cases/{registeredCase.Id}/conclusion-review",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(reviewV1);
        Assert.True(reviewV1.Readiness.IsReady);
        Assert.Equal((short)2, reviewV1.RuleEvaluation.SuggestedClassification);

        // 8. Conclude v1 -> CONCLUDED_LOCKED
        var concludeV1Resp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/conclude",
            new
            {
                finalClassification = 2,
                currentDiseasesSummary = "Cận thị nhẹ",
                recommendations = "Đeo kính đúng độ, khám định kỳ",
                rowVersion = reviewV1.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, concludeV1Resp.StatusCode);
        var conclusionV1 = await concludeV1Resp.Content.ReadFromJsonAsync<ConclusionVersionDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(conclusionV1);
        Assert.Equal((short)1, conclusionV1.VersionNo);
        Assert.True(conclusionV1.IsCurrent);

        var lockedCase = await receptionistClient.GetFromJsonAsync<ExamCaseDetailDto>(
            $"/api/v1/exam-cases/{registeredCase.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(lockedCase);
        Assert.Equal("CONCLUDED_LOCKED", lockedCase.Status);

        // 9. Export Mau 03 PDF v1
        var pdfV1Bytes = await DownloadAndAssertPdfAsync(bsNoiClient, $"/api/v1/exam-cases/{registeredCase.Id}/pdf");
        Assert.True(pdfV1Bytes.Length > 1000);

        // 10. Open amendment -> AMENDED
        var amendResp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/amend",
            new
            {
                amendmentReason = "Cập nhật lại kết quả Glucose máu đói và phân loại Nội tiết",
                rowVersion = lockedCase.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, amendResp.StatusCode);
        var amendResult = await amendResp.Content.ReadFromJsonAsync<OpenExamCaseAmendmentResultDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(amendResult);
        Assert.Equal("AMENDED", amendResult.Status);

        // 11. Update CLS_GLU to 8.2 (HIGH) & update NOI_NOI_TIET to classification 3
        var gluDetailBeforeAmend = await clsClient.GetFromJsonAsync<DiagnosticOrderDetailDto>(
            $"/api/v1/diagnostic-orders/{gluOrderId}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(gluDetailBeforeAmend);

        var updateGluResp = await clsClient.PutAsJsonAsync(
            $"/api/v1/diagnostic-orders/{gluOrderId}/result",
            new
            {
                resultNumeric = 8.2m,
                resultText = (string?)null,
                resultDetailsJson = (string?)null,
                abnormalFlag = "HIGH",
                attachmentUrl = (string?)null,
                rowVersion = gluDetailBeforeAmend.RowVersion,
                reason = "Hiệu chỉnh kết quả sau đối chiếu máy sinh hóa"
            });
        Assert.Equal(HttpStatusCode.OK, updateGluResp.StatusCode);
        var updatedGlu = await updateGluResp.Content.ReadFromJsonAsync<DiagnosticOrderDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(updatedGlu);
        Assert.Equal("HIGH", updatedGlu.AbnormalFlag);

        var noiTietStation = lockedCase.Stations.Single(s => s.SpecialtyId == IntegrationTestIds.SpecialtyNoiNoiTiet);
        var reopenResp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/stations/{noiTietStation.Id}/reopen",
            new { reason = "Mở lại cập nhật phân loại Nội tiết theo Glucose mới" });
        Assert.Equal(HttpStatusCode.OK, reopenResp.StatusCode);
        var reopenedNoiTiet = await reopenResp.Content.ReadFromJsonAsync<ClinicalStationDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(reopenedNoiTiet);

        var examineNoiTietResp = await bsNoiClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/stations/{noiTietStation.Id}/examine",
            new
            {
                targetStatus = "COMPLETED",
                specialtyConclusion = "Tăng đường huyết đói",
                specialtyClassification = (short)3,
                observations = IntegrationTestHelpers.BuildNormalObservations(reopenedNoiTiet),
                rowVersion = reopenedNoiTiet.RowVersion,
                reason = "Cập nhật kết luận Nội tiết"
            });
        Assert.Equal(HttpStatusCode.OK, examineNoiTietResp.StatusCode);

        // 12. Review & conclude v2 (supersedes v1, classification 3)
        var reviewV2 = await bsNoiClient.GetFromJsonAsync<ExamCaseConclusionReviewDto>(
            $"/api/v1/exam-cases/{registeredCase.Id}/conclusion-review",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(reviewV2);
        Assert.True(reviewV2.AmendmentHasChanges);
        Assert.Equal((short)3, reviewV2.RuleEvaluation.SuggestedClassification);

        var concludeV2Resp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{registeredCase.Id}/conclude",
            new
            {
                finalClassification = 3,
                currentDiseasesSummary = "Cận thị nhẹ; Theo dõi tăng đường huyết đói",
                recommendations = "Kiểm tra HbA1c, tái khám Nội tiết",
                rowVersion = reviewV2.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, concludeV2Resp.StatusCode);
        var conclusionV2 = await concludeV2Resp.Content.ReadFromJsonAsync<ConclusionVersionDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(conclusionV2);
        Assert.Equal((short)2, conclusionV2.VersionNo);
        Assert.Equal(conclusionV1.Id, conclusionV2.SupersedesId);
        Assert.True(conclusionV2.IsCurrent);

        // 13. Export both v2 (latest) and v1 (historical ?versionId=) PDFs
        await DownloadAndAssertPdfAsync(bsNoiClient, $"/api/v1/exam-cases/{registeredCase.Id}/pdf");
        await DownloadAndAssertPdfAsync(bsNoiClient, $"/api/v1/exam-cases/{registeredCase.Id}/pdf?versionId={conclusionV1.Id}");

        // 14. Verify audit logs and patient exam history
        var auditLogs = await bsNoiClient.GetFromJsonAsync<List<ExamCaseAuditLogDto>>(
            $"/api/v1/exam-cases/{registeredCase.Id}/audit-logs",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(auditLogs);
        Assert.Contains(auditLogs, l => l.Action == "OPEN_AMENDMENT");
        Assert.Contains(auditLogs, l => l.Action.Contains("CONCLUDE", StringComparison.OrdinalIgnoreCase));

        var history = await bsNoiClient.GetFromJsonAsync<List<PatientExamHistoryItemDto>>(
            $"/api/v1/patients/{patient.Id}/exam-history",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(history);
        var historyItem = Assert.Single(history);
        Assert.Equal(registeredCase.Id, historyItem.ExamCaseId);
        Assert.Equal(2, historyItem.ConclusionVersionCount);
        Assert.Equal((short)3, historyItem.FinalClassification);
    }

    private static async Task CompleteStationAsync(
        HttpClient client,
        ExamCaseDetailDto examCase,
        Guid specialtyId,
        string conclusion,
        short classification)
    {
        var station = examCase.Stations.Single(s => s.SpecialtyId == specialtyId);
        var detail = await client.GetFromJsonAsync<ClinicalStationDetailDto>(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{station.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(detail);

        var resp = await client.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{station.Id}/examine",
            new
            {
                targetStatus = "COMPLETED",
                specialtyConclusion = conclusion,
                specialtyClassification = classification,
                observations = IntegrationTestHelpers.BuildNormalObservations(detail),
                rowVersion = detail.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    private static decimal GetNormalNumericValue(string serviceCode) => serviceCode switch
    {
        "CLS_GLU" => 5.1m,
        "CLS_UREA" => 5.0m,
        "CLS_CREA" => 80m,
        "CLS_AST" => 22m,
        "CLS_ALT" => 24m,
        _ => 5.0m
    };

    private static async Task<byte[]> DownloadAndAssertPdfAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1000, $"Expected PDF > 1000 bytes from {url}, got {bytes.Length}.");
        Assert.Equal(PdfMagicBytes, bytes[..5]);
        return bytes;
    }
}
