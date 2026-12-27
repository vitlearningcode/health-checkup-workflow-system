using Ksk.Modules.HealthCheck.Application.Reporting.Pdf;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Reporting.Excel;

public sealed record CorporateSummaryEmployeeRowDto(
    int Index,
    string CaseCode,
    string CitizenId,
    string FullName,
    string Gender,
    DateOnly DateOfBirth,
    string Status,
    short? FinalClassification,
    string? CurrentDiseasesSummary,
    DateTimeOffset? ConcludedAt,
    int VersionCount);

public sealed record CorporateSummaryReportModel(
    string ContractCode,
    string CompanyName,
    string TaxCode,
    string ContactPerson,
    string ContactPhone,
    DateOnly StartDate,
    DateOnly EndDate,
    int ExpectedHeadcount,
    int TotalImportedCases,
    int CheckedInCount,
    int InProgressCount,
    int ConcludedCount,
    int CancelledCount,
    IReadOnlyDictionary<int, int> ClassificationCounts,
    IReadOnlyList<CorporateSummaryEmployeeRowDto> Employees);

public interface ICorporateSummaryExcelService
{
    byte[] GenerateSummaryReport(CorporateSummaryReportModel model);
}

public sealed record ExportCorporateSummaryReportQuery(Guid ContractId)
    : IRequest<Result<ExportedFileDto>>;
