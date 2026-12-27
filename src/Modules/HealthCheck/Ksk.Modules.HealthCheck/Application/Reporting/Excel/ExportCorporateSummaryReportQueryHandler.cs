using Ksk.Modules.HealthCheck.Application.Reporting.Pdf;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Reporting.Excel;

internal sealed class ExportCorporateSummaryReportQueryHandler(
    ICorporateContractRepository contractRepository,
    IConclusionRepository conclusionRepository,
    ICorporateSummaryExcelService excelService)
    : IRequestHandler<ExportCorporateSummaryReportQuery, Result<ExportedFileDto>>
{
    public async Task<Result<ExportedFileDto>> Handle(
        ExportCorporateSummaryReportQuery request,
        CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdWithPackagesAsync(request.ContractId, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound(
                "CorporateContract.NotFound",
                $"Không tìm thấy hợp đồng khám đoàn '{request.ContractId}'.");
        }

        var cases = await conclusionRepository.ListQueueCasesAsync(
            new ConclusionQueueFilter([], CorporateContractId: request.ContractId),
            cancellationToken);

        var sortedCases = cases
            .OrderBy(c => c.CaseCode, StringComparer.Ordinal)
            .ToList();

        var checkedInCount = sortedCases.Count(c =>
            c.Status is ExamCaseStatuses.InProgress
                or ExamCaseStatuses.ReadyForConclusion
                or ExamCaseStatuses.ConcludedLocked
                or ExamCaseStatuses.Amended);

        var inProgressCount = sortedCases.Count(c =>
            c.Status is ExamCaseStatuses.InProgress
                or ExamCaseStatuses.ReadyForConclusion
                or ExamCaseStatuses.Amended);

        var concludedCount = sortedCases.Count(c => c.Status == ExamCaseStatuses.ConcludedLocked);
        var cancelledCount = sortedCases.Count(c => c.Status == ExamCaseStatuses.Cancelled);

        var classificationCounts = new Dictionary<int, int>
        {
            [1] = 0,
            [2] = 0,
            [3] = 0,
            [4] = 0,
            [5] = 0
        };

        var employees = new List<CorporateSummaryEmployeeRowDto>(sortedCases.Count);
        for (var i = 0; i < sortedCases.Count; i++)
        {
            var c = sortedCases[i];
            var current = c.ConclusionVersions.FirstOrDefault(v => v.IsCurrent)
                ?? c.ConclusionVersions.OrderByDescending(v => v.VersionNo).FirstOrDefault();

            if (current?.FinalClassification is >= 1 and <= 5)
            {
                classificationCounts[current.FinalClassification.Value]++;
            }

            employees.Add(new CorporateSummaryEmployeeRowDto(
                Index: i + 1,
                CaseCode: c.CaseCode,
                CitizenId: c.Patient.CitizenId,
                FullName: c.Patient.FullName,
                Gender: c.Patient.Gender == PatientGenders.Female ? "Nữ" : "Nam",
                DateOfBirth: c.Patient.DateOfBirth,
                Status: c.Status,
                FinalClassification: current?.FinalClassification,
                CurrentDiseasesSummary: current?.CurrentDiseasesSummary,
                ConcludedAt: current?.ConcludedAt ?? c.ConcludedAt,
                VersionCount: c.ConclusionVersions.Count));
        }

        var model = new CorporateSummaryReportModel(
            contract.ContractCode,
            contract.CompanyName,
            contract.TaxCode,
            contract.ContactPerson,
            contract.ContactPhone,
            contract.StartDate,
            contract.EndDate,
            contract.ExpectedHeadcount,
            sortedCases.Count,
            checkedInCount,
            inProgressCount,
            concludedCount,
            cancelledCount,
            classificationCounts,
            employees);

        var bytes = excelService.GenerateSummaryReport(model);
        var safeCode = contract.ContractCode.Replace('/', '-').Replace('\\', '-');
        return new ExportedFileDto(
            bytes,
            $"BaoCao_TongHop_KSK_{safeCode}.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }
}
