using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Ksk.IntegrationTests.Infrastructure;
using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Npgsql;

namespace Ksk.IntegrationTests.Integrity;

[Collection(IntegrationTestCollection.Name)]
public sealed class DatabaseTriggersAndConcurrencyTests(PostgreSqlWebAppFixture fixture)
{
    [Fact]
    public async Task ConcludedLockedCase_ShouldBlockAllClinicalMutationsViaApiAndDbTriggers()
    {
        using var nurseClient = await fixture.CreateAuthenticatedClientAsync("dieuduong01");
        using var bsNoiClient = await fixture.CreateAuthenticatedClientAsync("bs.noi01");
        using var clsClient = await fixture.CreateAuthenticatedClientAsync("cls.khoa01");

        // API rejections on locked Case 5
        var vitalsResp = await nurseClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase5Locked}/vitals",
            new
            {
                heightCm = 170,
                weightKg = 70,
                systolicBp = 120,
                diastolicBp = 80,
                rowVersion = 1
            });
        Assert.Contains(vitalsResp.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity });

        var stationResp = await bsNoiClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase5Locked}/stations/{IntegrationTestIds.SeededCase5NoiTuanHoanStation}/examine",
            new
            {
                targetStatus = "COMPLETED",
                specialtyConclusion = "Sửa trái phép hồ sơ khóa",
                specialtyClassification = 1,
                observations = Array.Empty<object>(),
                rowVersion = 1
            });
        Assert.Contains(stationResp.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity });

        var clsResp = await clsClient.PutAsJsonAsync(
            $"/api/v1/diagnostic-orders/{IntegrationTestIds.SeededCase5GluOrder}/result",
            new
            {
                resultNumeric = 5.5m,
                resultText = (string?)null,
                resultDetailsJson = (string?)null,
                abnormalFlag = "NORMAL",
                attachmentUrl = (string?)null,
                rowVersion = 1
            });
        Assert.Contains(clsResp.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity });

        // Direct PostgreSQL trigger checks (SqlState P0001)
        await using var conn = await fixture.OpenConnectionAsync();

        var vitalsPgEx = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteNonQueryAsync(conn,
                "UPDATE ksk.vital_signs SET weight_kg = 99 WHERE exam_case_id = @id",
                ("@id", IntegrationTestIds.SeededCase5Locked)));
        Assert.Equal("P0001", vitalsPgEx.SqlState);

        var stationPgEx = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteNonQueryAsync(conn,
                "UPDATE ksk.station_executions SET specialty_conclusion = 'hack' WHERE id = @id",
                ("@id", IntegrationTestIds.SeededCase5NoiTuanHoanStation)));
        Assert.Equal("P0001", stationPgEx.SqlState);

        var conclusionPgEx = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteNonQueryAsync(conn,
                "DELETE FROM ksk.conclusion_versions WHERE exam_case_id = @id",
                ("@id", IntegrationTestIds.SeededCase5Locked)));
        Assert.Equal("P0001", conclusionPgEx.SqlState);

        var auditUpdateEx = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteNonQueryAsync(conn,
                "UPDATE audit.audit_logs SET reason = 'tampered' WHERE entity_id = @id",
                ("@id", IntegrationTestIds.SeededCase5Locked)));
        Assert.Equal("P0001", auditUpdateEx.SqlState);

        var auditDeleteEx = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteNonQueryAsync(conn,
                "DELETE FROM audit.audit_logs WHERE entity_id = @id",
                ("@id", IntegrationTestIds.SeededCase5Locked)));
        Assert.Equal("P0001", auditDeleteEx.SqlState);

        var tplPgEx = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteNonQueryAsync(conn,
                "UPDATE catalog.exam_template_versions SET min_age_years = 16 WHERE status = 'ACTIVE'"));
        Assert.Equal("P0001", tplPgEx.SqlState);
    }

    [Fact]
    public async Task OptimisticConcurrency_StaleRowVersion_ShouldReturn409Conflict()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");
        using var cashierClient = await fixture.CreateAuthenticatedClientAsync("thungan01");
        using var nurseClient = await fixture.CreateAuthenticatedClientAsync("dieuduong01");
        using var clsClient = await fixture.CreateAuthenticatedClientAsync("cls.khoa01");
        using var bsNoiClient = await fixture.CreateAuthenticatedClientAsync("bs.noi01");

        var patient = await IntegrationTestHelpers.CreatePatientAsync(
            receptionistClient,
            "Nguyễn Kiểm Thử Đồng Thời",
            "MALE");
        var examCase = await IntegrationTestHelpers.RegisterIndividualCaseAsync(
            receptionistClient,
            patient.Id,
            IntegrationTestIds.PackagePeriodicMale);
        await IntegrationTestHelpers.ConfirmUpfrontPaymentAsync(cashierClient, examCase.Id);

        // Vitals concurrency conflict
        var firstVitals = await nurseClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/vitals",
            new
            {
                heightCm = 172m,
                weightKg = 68m,
                systolicBp = 118,
                diastolicBp = 76,
                pulseRate = 72,
                respiratoryRate = 16,
                temperatureC = 36.6m,
                physicalClassification = 1,
                rowVersion = (int?)null
            });
        Assert.Equal(HttpStatusCode.OK, firstVitals.StatusCode);
        var vitalsV1 = await firstVitals.Content.ReadFromJsonAsync<VitalSignsDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(vitalsV1);

        var secondVitals = await nurseClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/vitals",
            new
            {
                heightCm = 172m,
                weightKg = 69m,
                systolicBp = 120,
                diastolicBp = 78,
                pulseRate = 74,
                respiratoryRate = 16,
                temperatureC = 36.6m,
                physicalClassification = 1,
                rowVersion = vitalsV1.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, secondVitals.StatusCode);

        var staleVitals = await nurseClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/vitals",
            new
            {
                heightCm = 172m,
                weightKg = 71m,
                systolicBp = 122,
                diastolicBp = 80,
                pulseRate = 75,
                respiratoryRate = 16,
                temperatureC = 36.6m,
                physicalClassification = 1,
                rowVersion = vitalsV1.RowVersion
            });
        Assert.Equal(HttpStatusCode.Conflict, staleVitals.StatusCode);

        // Diagnostic result concurrency conflict
        var gluOrder = examCase.DiagnosticOrders.Single(o => o.ServiceCode == "CLS_GLU");
        var gluDetail = await clsClient.GetFromJsonAsync<DiagnosticOrderDetailDto>(
            $"/api/v1/diagnostic-orders/{gluOrder.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(gluDetail);

        var firstResult = await clsClient.PutAsJsonAsync(
            $"/api/v1/diagnostic-orders/{gluOrder.Id}/result",
            new
            {
                resultNumeric = 5.2m,
                resultText = (string?)null,
                resultDetailsJson = (string?)null,
                abnormalFlag = "NORMAL",
                attachmentUrl = (string?)null,
                rowVersion = gluDetail.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, firstResult.StatusCode);
        var updatedOrder = await firstResult.Content.ReadFromJsonAsync<DiagnosticOrderDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(updatedOrder);
        Assert.True(updatedOrder.RowVersion > gluDetail.RowVersion);

        var staleResult = await clsClient.PutAsJsonAsync(
            $"/api/v1/diagnostic-orders/{gluOrder.Id}/result",
            new
            {
                resultNumeric = 5.9m,
                resultText = (string?)null,
                resultDetailsJson = (string?)null,
                abnormalFlag = "NORMAL",
                attachmentUrl = (string?)null,
                rowVersion = gluDetail.RowVersion
            });
        Assert.Equal(HttpStatusCode.Conflict, staleResult.StatusCode);

        // Conclude concurrency conflict (without mutating Case 4)
        var staleConclude = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase4Ready}/conclude",
            new
            {
                finalClassification = 2,
                rowVersion = 999
            });
        Assert.Equal(HttpStatusCode.Conflict, staleConclude.StatusCode);
    }

    [Fact]
    public async Task CorporateBatchImport_DuplicateSha256File_ShouldReturn409Conflict()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");
        var contract = await IntegrationTestHelpers.CreateCorporateContractAsync(receptionistClient);

        var excelBytes = IntegrationTestHelpers.BuildCorporateEmployeesExcelBytes(
            (PostgreSqlWebAppFixture.NextUniqueCccd(), "Nhân Viên Trùng Hash", "15/05/1994", "MALE", "Tỉnh An Giang", "Phường Mỹ Bình"));

        var firstUpload = await UploadExcelAsync(receptionistClient, contract.Id, "danh-sach-dup.xlsx", excelBytes);
        Assert.Equal(HttpStatusCode.Created, firstUpload.StatusCode);

        var duplicateUpload = await UploadExcelAsync(receptionistClient, contract.Id, "danh-sach-dup-copy.xlsx", excelBytes);
        Assert.Equal(HttpStatusCode.Conflict, duplicateUpload.StatusCode);
        Assert.Equal("BatchImport.DuplicateFileHash", await IntegrationTestHelpers.ReadProblemCodeAsync(duplicateUpload));
    }

    [Fact]
    public async Task ExemptStation_WithExistingDraftObservations_ShouldClearDraftAndPassTrigger()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");
        using var cashierClient = await fixture.CreateAuthenticatedClientAsync("thungan01");
        using var bsSanClient = await fixture.CreateAuthenticatedClientAsync("bs.san01");

        var patient = await IntegrationTestHelpers.CreatePatientAsync(
            receptionistClient,
            "Lê Thị Miễn Khám",
            "FEMALE");
        var examCase = await IntegrationTestHelpers.RegisterIndividualCaseAsync(
            receptionistClient,
            patient.Id,
            IntegrationTestIds.PackageWorkBasic,
            purposeType: "STUDY_OR_WORK");
        await IntegrationTestHelpers.ConfirmUpfrontPaymentAsync(cashierClient, examCase.Id);

        var sanStation = examCase.Stations.Single(s => s.SpecialtyId == IntegrationTestIds.SpecialtySanPk);
        Assert.True(sanStation.AllowExemption);

        var detail = await bsSanClient.GetFromJsonAsync<ClinicalStationDetailDto>(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{sanStation.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(detail);

        var draftResp = await bsSanClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{sanStation.Id}/examine",
            new
            {
                targetStatus = "IN_PROGRESS",
                specialtyConclusion = "Ghi nháp tạm trước khi miễn khám",
                specialtyClassification = (short?)null,
                observations = IntegrationTestHelpers.BuildNormalObservations(detail),
                rowVersion = detail.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, draftResp.StatusCode);
        var afterDraft = await draftResp.Content.ReadFromJsonAsync<ClinicalStationDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(afterDraft);

        await using var conn = await fixture.OpenConnectionAsync();
        var draftObsCount = await ExecuteScalarLongAsync(conn,
            "SELECT COUNT(*) FROM ksk.clinical_observations WHERE station_execution_id = @id",
            ("@id", sanStation.Id));
        Assert.True(draftObsCount > 0);

        var exemptResp = await bsSanClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{sanStation.Id}/exempt",
            new
            {
                exemptionReason = "Người khám chưa lập gia đình, đề nghị miễn khám phụ khoa xâm lấn",
                rowVersion = afterDraft.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, exemptResp.StatusCode);

        var exempted = await exemptResp.Content.ReadFromJsonAsync<ClinicalStationDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(exempted);
        Assert.Equal("EXEMPTED", exempted.Status);

        var afterExemptObsCount = await ExecuteScalarLongAsync(conn,
            "SELECT COUNT(*) FROM ksk.clinical_observations WHERE station_execution_id = @id",
            ("@id", sanStation.Id));
        Assert.Equal(0, afterExemptObsCount);
    }

    [Fact]
    public async Task AmendmentAndOverrideReason_ShorterThan10Chars_ShouldReturn400()
    {
        using var bsNoiClient = await fixture.CreateAuthenticatedClientAsync("bs.noi01");

        var shortAmendResp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase5Locked}/amend",
            new
            {
                amendmentReason = "Quá ngắn"
            });
        Assert.Equal(HttpStatusCode.BadRequest, shortAmendResp.StatusCode);

        var case4 = await bsNoiClient.GetFromJsonAsync<ExamCaseDetailDto>(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase4Ready}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(case4);

        var shortOverrideResp = await bsNoiClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase4Ready}/conclude",
            new
            {
                finalClassification = 4,
                overrideReason = "Ngắn",
                rowVersion = case4.RowVersion
            });
        Assert.Equal(HttpStatusCode.BadRequest, shortOverrideResp.StatusCode);
        Assert.Equal("Conclusion.OverrideReasonRequired", await IntegrationTestHelpers.ReadProblemCodeAsync(shortOverrideResp));
    }

    private static async Task<HttpResponseMessage> UploadExcelAsync(
        HttpClient client,
        Guid contractId,
        string fileName,
        byte[] content)
    {
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(fileContent, "file", fileName);
        return await client.PostAsync($"/api/v1/corporate-contracts/{contractId}/batch-imports/validate", form);
    }

    private static async Task ExecuteNonQueryAsync(
        NpgsqlConnection conn,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in parameters)
        {
            cmd.Parameters.AddWithValue(name, value);
        }

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> ExecuteScalarLongAsync(
        NpgsqlConnection conn,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in parameters)
        {
            cmd.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }
}
