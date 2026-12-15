using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Domain.Repositories;

public interface IPractitionerRepository
{
    Task<IReadOnlyList<Practitioner>> ListAsync(
        bool? activeOnly,
        bool? canConcludeKsk,
        string? search,
        CancellationToken cancellationToken = default);

    Task<Practitioner?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string practitionerCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByLicenseNumberAsync(
        string licenseNumber,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByUserAccountIdAsync(
        Guid userAccountId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PractitionerSpecialty>> ListAssignmentsAsync(
        Guid practitionerId,
        CancellationToken cancellationToken = default);

    Task<PractitionerSpecialty?> GetAssignmentAsync(
        Guid practitionerId,
        Guid assignmentId,
        CancellationToken cancellationToken = default);

    Task<bool> AssignmentPeriodExistsAsync(
        Guid practitionerId,
        Guid specialtyId,
        DateOnly effectiveFrom,
        CancellationToken cancellationToken = default);

    void Add(Practitioner practitioner);

    void AddAssignment(PractitionerSpecialty assignment);

    void RemoveAssignment(PractitionerSpecialty assignment);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
