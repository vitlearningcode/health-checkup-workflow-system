using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Dtos;

public sealed record CorporateContractDto(
    Guid Id,
    string ContractCode,
    string CompanyName,
    string TaxCode,
    string ContactPerson,
    string ContactPhone,
    Guid DefaultPackageMaleId,
    string DefaultPackageMaleCode,
    string DefaultPackageMaleName,
    Guid DefaultPackageFemaleId,
    string DefaultPackageFemaleCode,
    string DefaultPackageFemaleName,
    int ExpectedHeadcount,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    int RowVersion,
    DateTimeOffset CreatedAt);

public sealed record BatchRowValidationErrorDto(
    string Field,
    string Message);

public sealed record BatchImportRowDto(
    Guid Id,
    int RowNumber,
    string RawPayloadJson,
    string Status,
    string? ValidationErrorsJson,
    Guid? CreatedExamCaseId);

public sealed record BatchImportJobDto(
    Guid Id,
    Guid CorporateContractId,
    string ContractCode,
    string FileName,
    string FileHashSha256,
    int TotalRows,
    int ValidRows,
    int InvalidRows,
    int SkippedRows,
    int ImportedRows,
    string Status,
    Guid UploadedBy,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BatchImportRowDto> Rows);

public sealed record CorporateCheckInQueueItemDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string FullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string? PhoneNumber,
    Guid? ServicePackageId,
    string? ServicePackageName,
    decimal PackagePriceSnapshot,
    string BillingStatus,
    string Status,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? HistoryDeclaredAt);

internal static class CorporateMapper
{
    public static CorporateContractDto ToDto(CorporateContract contract) =>
        new(
            contract.Id,
            contract.ContractCode,
            contract.CompanyName,
            contract.TaxCode,
            contract.ContactPerson,
            contract.ContactPhone,
            contract.DefaultPackageMaleId,
            contract.DefaultPackageMale.PackageCode,
            contract.DefaultPackageMale.PackageName,
            contract.DefaultPackageFemaleId,
            contract.DefaultPackageFemale.PackageCode,
            contract.DefaultPackageFemale.PackageName,
            contract.ExpectedHeadcount,
            contract.StartDate,
            contract.EndDate,
            contract.Status,
            contract.RowVersion,
            contract.CreatedAt);

    public static BatchImportJobDto ToDto(BatchImportJob job) =>
        new(
            job.Id,
            job.CorporateContractId,
            job.CorporateContract.ContractCode,
            job.FileName,
            job.FileHashSha256,
            job.TotalRows,
            job.ValidRows,
            job.InvalidRows,
            job.SkippedRows,
            job.ImportedRows,
            job.Status,
            job.UploadedBy,
            job.CreatedAt,
            job.Rows
                .OrderBy(r => r.RowNumber)
                .Select(r => new BatchImportRowDto(
                    r.Id,
                    r.RowNumber,
                    r.RawPayloadJson,
                    r.Status,
                    r.ValidationErrorsJson,
                    r.CreatedExamCaseId))
                .ToList());
}
