using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Domain.Repositories;

public interface ISpecialtyRepository
{
    Task<IReadOnlyList<Specialty>> ListAsync(
        bool activeOnly,
        CancellationToken cancellationToken = default);

    Task<Specialty?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasChildrenAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default);

    void Add(Specialty specialty);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
