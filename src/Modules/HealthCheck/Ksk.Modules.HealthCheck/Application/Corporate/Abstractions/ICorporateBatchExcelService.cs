namespace Ksk.Modules.HealthCheck.Application.Corporate.Abstractions;

public sealed record ParsedCorporateExcelRow(
    int RowNumber,
    string? CitizenId,
    string? FullName,
    string? DateOfBirthRaw,
    DateOnly? DateOfBirth,
    string? GenderRaw,
    string? NormalizedGender,
    string? PhoneNumber,
    string? CurrentProvince,
    string? CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation);

public sealed record BatchImportErrorReportRow(
    int RowNumber,
    string? CitizenId,
    string? FullName,
    string? DateOfBirthRaw,
    string? GenderRaw,
    string? PhoneNumber,
    string? CurrentProvince,
    string? CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation,
    string Status,
    string ErrorMessages);

/// <summary>
/// Abstraction for generating, parsing, and reporting Corporate Batch Excel workbooks (DIP).
/// </summary>
public interface ICorporateBatchExcelService
{
    byte[] GenerateImportTemplate();

    IReadOnlyList<ParsedCorporateExcelRow> ParseEmployeeSheet(Stream xlsxStream);

    byte[] GenerateErrorReport(
        string contractCode,
        IReadOnlyList<BatchImportErrorReportRow> errorRows);
}
