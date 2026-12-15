using Ksk.Modules.Diagnostics.Domain.Entities;

namespace Ksk.Modules.Diagnostics.Domain.Repositories;

public interface IDiagnosticServiceRepository
{
    Task<IReadOnlyList<DiagnosticService>> ListAsync(
        string? category,
        bool? activeOnly,
        string? search,
        CancellationToken cancellationToken = default);

    Task<DiagnosticService?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByServiceCodeAsync(
        string serviceCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    void Add(DiagnosticService service);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
