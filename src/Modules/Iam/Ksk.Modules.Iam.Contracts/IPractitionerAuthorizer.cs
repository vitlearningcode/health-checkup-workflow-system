using Ksk.SharedKernel.Results;

namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Layer 2 clinical authorization contract enforcing GPHN license validity,
/// 2-level specialty scope (parent specialty authorizes child leaf specialties),
/// and KSK conclusion authority.
/// </summary>
public interface IPractitionerAuthorizer
{
    Task<Result<AuthorizedPractitionerDto>> AuthorizeActiveLicenseAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    Task<Result<AuthorizedPractitionerDto>> AuthorizeSpecialtyStationAsync(
        Guid userAccountId,
        Guid targetSpecialtyId,
        CancellationToken cancellationToken = default);

    Task<Result<AuthorizedPractitionerDto>> AuthorizeConclusionAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    Task<Result<AuthorizedPractitionerDto>> AuthorizePractitionerByIdAsync(
        Guid practitionerId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlySet<Guid>>> GetAuthorizedLeafSpecialtyIdsAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);
}
