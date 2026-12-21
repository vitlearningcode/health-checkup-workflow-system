namespace Ksk.Modules.Diagnostics.Contracts;

public sealed record DiagnosticCategoryQueueMetricDto(
    string Category,
    int PendingCount,
    int ResultedCount,
    int AbnormalCount);

public sealed record DiagnosticsReportingSummaryDto(
    decimal SupplementalDiagnosticValue,
    int TotalPendingOrders,
    int TotalResultedOrders,
    int TotalAbnormalOrders,
    IReadOnlyList<DiagnosticCategoryQueueMetricDto> CategoryMetrics);

/// <summary>
/// Cross-module read-only reporting gateway aggregating <c>diagnostics.*</c> tables
/// strictly inside the <c>diagnostics</c> schema.
/// </summary>
public interface IDiagnosticsReportingGateway
{
    Task<DiagnosticsReportingSummaryDto> GetReportingSummaryAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        IReadOnlyCollection<Guid>? examCaseIds = null,
        CancellationToken cancellationToken = default);
}
