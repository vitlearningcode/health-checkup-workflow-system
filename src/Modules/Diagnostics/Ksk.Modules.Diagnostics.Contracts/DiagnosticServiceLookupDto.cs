namespace Ksk.Modules.Diagnostics.Contracts;

/// <summary>
/// Cross-module read-only projection of <c>diagnostics.diagnostic_services</c>.
/// </summary>
public sealed record DiagnosticServiceLookupDto(
    Guid Id,
    string ServiceCode,
    string ServiceName,
    string Category,
    string ResultDataType,
    string? Unit,
    decimal DefaultPrice,
    bool IsActive);
