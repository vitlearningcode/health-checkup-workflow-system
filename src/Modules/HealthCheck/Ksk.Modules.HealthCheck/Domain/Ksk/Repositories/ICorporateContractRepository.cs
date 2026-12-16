using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public interface ICorporateContractRepository
{
    Task<IReadOnlyList<CorporateContract>> ListAsync(
        string? status,
        string? search,
        CancellationToken cancellationToken = default);

    Task<CorporateContract?> GetByIdWithPackagesAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string contractCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    void Add(CorporateContract contract);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
