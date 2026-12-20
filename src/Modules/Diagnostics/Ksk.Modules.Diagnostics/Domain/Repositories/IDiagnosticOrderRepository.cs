using Ksk.Modules.Diagnostics.Domain.Entities;

namespace Ksk.Modules.Diagnostics.Domain.Repositories;

public interface IDiagnosticOrderRepository
{
    Task<IReadOnlyList<DiagnosticOrder>> ListQueueAsync(
        IReadOnlyCollection<Guid> allowedExamCaseIds,
        string? category,
        string? status,
        CancellationToken cancellationToken = default);

    Task<DiagnosticOrder?> GetByIdWithServiceAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<bool> HasPendingOrderAsync(
        Guid examCaseId,
        Guid diagnosticServiceId,
        CancellationToken cancellationToken = default);

    void Add(DiagnosticOrder order);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
