using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Domain.Repositories;

/// <summary>
/// Read/lookup repository for IAM authentication and practitioner authorization checks.
/// </summary>
public interface IIamAuthRepository
{
    Task<UserAccount?> GetUserWithPractitionerByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default);

    Task<UserAccount?> GetUserWithPractitionerByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Practitioner?> GetPractitionerWithSpecialtiesByUserIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    Task<Practitioner?> GetPractitionerByIdAsync(
        Guid practitionerId,
        CancellationToken cancellationToken = default);

    Task<Specialty?> GetSpecialtyByIdAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Specialty>> GetActiveLeafSpecialtiesByParentIdsAsync(
        IReadOnlyCollection<Guid> parentSpecialtyIds,
        CancellationToken cancellationToken = default);
}
