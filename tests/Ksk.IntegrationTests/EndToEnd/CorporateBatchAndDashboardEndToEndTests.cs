using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Ksk.IntegrationTests.Infrastructure;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;

namespace Ksk.IntegrationTests.EndToEnd;

[Collection(IntegrationTestCollection.Name)]
public sealed class CorporateBatchAndDashboardEndToEndTests(PostgreSqlWebAppFixture fixture)
{
    [Fact]
    public async Task CorporateBatchWorkflow_TemplateValidateCommitCheckInSummaryAndDashboard_ShouldSucceed()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");

        // 1. Create corporate contract & download Excel import template
        var contract = await IntegrationTestHelpers.CreateCorporateContractAsync(receptionistClient);

        var templateResp = await receptionistClient.GetAsync("/api/v1/corporate-contracts/import-template");
        Assert.Equal(HttpStatusCode.OK, templateResp.StatusCode);
        var templateBytes = await templateResp.Content.ReadAsByteArrayAsync();
        using (var templateMs = new MemoryStream(templateBytes))
        using (var templateWb = new XLWorkbook(templateMs))
        {
            Assert.Contains(templateWb.Worksheets, ws => ws.Name == "DanhSachNhanSu");
        }

        // 2. Build 2-employee xlsx (1 male, 1 female) & validate
        var maleCccd = PostgreSqlWebAppFixture.NextUniqueCccd();
        var femaleCccd = PostgreSqlWebAppFixture.NextUniqueCccd();
        const string maleName = "Trần Minh Quân E2E";
        const string femaleName = "Phạm Thị Lan E2E";

        var uploadBytes = IntegrationTestHelpers.BuildCorporateEmployeesExcelBytes(
            (maleCccd, maleName, "12/04/1993", "MALE", "Tỉnh An Giang", "Phường Mỹ Bình"),
            (femaleCccd, femaleName, "25/09/1996", "FEMALE", "Tỉnh An Giang", "Phường Mỹ Quý"));

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(uploadBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        content.Add(fileContent, "file", "nhan-su-e2e.xlsx");

        var validateResp = await receptionistClient.PostAsync(
            $"/api/v1/corporate-contracts/{contract.Id}/batch-imports/validate",
            content);
        Assert.Equal(HttpStatusCode.Created, validateResp.StatusCode);

        var validatedJob = await validateResp.Content.ReadFromJsonAsync<BatchImportJobDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(validatedJob);
        Assert.Equal("VALIDATED", validatedJob.Status);
        Assert.Equal(2, validatedJob.TotalRows);
        Assert.Equal(2, validatedJob.ValidRows);
        Assert.Equal(0, validatedJob.InvalidRows);

        // 3. Commit batch import
        var commitResp = await receptionistClient.PostAsync(
            $"/api/v1/corporate-contracts/batch-imports/{validatedJob.Id}/commit",
            content: null);
        Assert.Equal(HttpStatusCode.OK, commitResp.StatusCode);

        var committedJob = await commitResp.Content.ReadFromJsonAsync<BatchImportJobDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(committedJob);
        Assert.Equal("COMPLETED", committedJob.Status);
        Assert.Equal(2, committedJob.ImportedRows);

        // 4. Verify check-in queue & check in first employee with 22-question history
        var queue = await receptionistClient.GetFromJsonAsync<List<CorporateCheckInQueueItemDto>>(
            $"/api/v1/corporate-contracts/{contract.Id}/check-in-queue",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(queue);
        Assert.Equal(2, queue.Count);
        Assert.All(queue, item => Assert.Equal("REGISTERED", item.Status));

        var firstEmployee = queue[0];
        var checkInResp = await receptionistClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{firstEmployee.ExamCaseId}/check-in",
            new { medicalHistory = MedicalHistoryPayloadDto.CreateDefault() });
        Assert.Equal(HttpStatusCode.OK, checkInResp.StatusCode);
        var checkedInCase = await checkInResp.Content.ReadFromJsonAsync<ExamCaseDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(checkedInCase);
        Assert.Equal("IN_PROGRESS", checkedInCase.Status);

        // 5. Download corporate summary report & verify both sheets + employee data
        var summaryResp = await receptionistClient.GetAsync(
            $"/api/v1/corporate-contracts/{contract.Id}/summary-report");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
        var summaryBytes = await summaryResp.Content.ReadAsByteArrayAsync();

        using (var summaryMs = new MemoryStream(summaryBytes))
        using (var summaryWb = new XLWorkbook(summaryMs))
        {
            Assert.Contains(summaryWb.Worksheets, ws => ws.Name == "Tong_Hop");
            var detailSheet = summaryWb.Worksheets.FirstOrDefault(ws => ws.Name == "Danh_Sach_Ket_Qua");
            Assert.NotNull(detailSheet);

            var allValues = detailSheet.CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains(allValues, v => v.Contains(maleName, StringComparison.Ordinal));
            Assert.Contains(allValues, v => v.Contains(femaleName, StringComparison.Ordinal));
            Assert.Contains(allValues, v => v.Contains(maleCccd, StringComparison.Ordinal));
            Assert.Contains(allValues, v => v.Contains(femaleCccd, StringComparison.Ordinal));
        }

        // 6. Verify Management Dashboard reflects exact KPI counts for the contract
        var dashboard = await receptionistClient.GetFromJsonAsync<DashboardOverviewDto>(
            $"/api/v1/dashboard/overview?contractId={contract.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(dashboard);
        Assert.Equal(2, dashboard.Kpis.TotalCases);
        Assert.Equal(2, dashboard.Kpis.CorporateCaseCount);
        Assert.Equal(1, dashboard.Kpis.RegisteredCount);
        Assert.Equal(1, dashboard.Kpis.InProgressCount);

        var progress = Assert.Single(dashboard.CorporateContractsProgress, p => p.ContractId == contract.Id);
        Assert.Equal(2, progress.RegisteredCount);
        Assert.Equal(1, progress.CheckedInCount);
    }
}
