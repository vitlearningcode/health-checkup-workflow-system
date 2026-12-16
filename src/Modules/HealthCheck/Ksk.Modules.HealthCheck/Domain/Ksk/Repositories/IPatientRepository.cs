using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public interface IPatientRepository
{
    Task<IReadOnlyList<Patient>> SearchAsync(
        string? search,
        string? citizenId,
        string? fullName,
        string? phoneNumber,
        CancellationToken cancellationToken = default);

    Task<Patient?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Patient?> GetByIdentityAsync(
        string citizenIdType,
        string nationalityCode,
        string citizenId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByIdentityAsync(
        string citizenIdType,
        string nationalityCode,
        string citizenId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    void Add(Patient patient);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
