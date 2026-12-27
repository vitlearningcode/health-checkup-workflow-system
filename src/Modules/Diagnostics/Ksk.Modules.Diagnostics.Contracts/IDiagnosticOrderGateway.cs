using Ksk.SharedKernel.Results;

namespace Ksk.Modules.Diagnostics.Contracts;

/// <summary>
/// Cross-module gateway allowing <c>HealthCheck</c> to spawn, read, and cancel initial
/// <c>diagnostics.diagnostic_orders</c> without cross-schema foreign keys or direct DbContext sharing.
/// </summary>
public interface IDiagnosticOrderGateway
{
    Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(
        CreateInitialDiagnosticOrdersRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(
        IReadOnlyCollection<Guid> examCaseIds,
        CancellationToken cancellationToken = default);

    Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task CancelPendingOrdersByExamCaseAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);
}
