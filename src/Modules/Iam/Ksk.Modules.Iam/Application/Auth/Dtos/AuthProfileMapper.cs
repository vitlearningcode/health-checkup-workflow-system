using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;

namespace Ksk.Modules.Iam.Application.Auth.Dtos;

internal sealed class AuthProfileMapper(
    IIamAuthRepository iamRepository,
    IClock clock)
{
    public async Task<CurrentUserResponse> MapAsync(
        UserAccount user,
        CancellationToken cancellationToken)
    {
        PractitionerProfileDto? practitionerProfile = null;

        if (user.Practitioner is not null)
        {
            var today = clock.Today;
            var practitioner = user.Practitioner;

            var activeAssignments = practitioner.PractitionerSpecialties
                .Where(ps =>
                    ps.IsActive &&
                    ps.Specialty.IsActive &&
                    ps.EffectiveFrom <= today &&
                    (ps.EffectiveTo is null || ps.EffectiveTo >= today))
                .OrderBy(ps => ps.Specialty.DisplayOrder)
                .ToList();

            var assignedDtos = activeAssignments
                .Select(ps => new AssignedSpecialtyDto(
                    ps.SpecialtyId,
                    ps.Specialty.Code,
                    ps.Specialty.Name,
                    ps.Specialty.IsLeaf,
                    ps.AssignmentDecisionNo,
                    ps.EffectiveFrom,
                    ps.EffectiveTo))
                .ToList();

            var parentIds = activeAssignments
                .Where(ps => !ps.Specialty.IsLeaf)
                .Select(ps => ps.SpecialtyId)
                .Distinct()
                .ToList();

            var expandedChildren = await iamRepository.GetActiveLeafSpecialtiesByParentIdsAsync(
                parentIds,
                cancellationToken);

            var leafSpecialties = activeAssignments
                .Where(ps => ps.Specialty.IsLeaf)
                .Select(ps => ps.Specialty)
                .Concat(expandedChildren)
                .DistinctBy(s => s.Id)
                .OrderBy(s => s.DisplayOrder)
                .Select(s => new AuthorizedLeafSpecialtyDto(
                    s.Id,
                    s.ParentSpecialtyId,
                    s.Code,
                    s.Name,
                    s.DisplayOrder))
                .ToList();

            var isLicenseValid = practitioner.IsActive &&
                (!practitioner.LicenseExpiryDate.HasValue || practitioner.LicenseExpiryDate.Value >= today);

            practitionerProfile = new PractitionerProfileDto(
                practitioner.Id,
                practitioner.PractitionerCode,
                practitioner.FullName,
                practitioner.ProfessionalTitle,
                practitioner.LicenseNumber,
                practitioner.LicenseIssuedDate,
                practitioner.LicenseExpiryDate,
                isLicenseValid,
                practitioner.CanConcludeKsk,
                practitioner.SignatureImageUrl,
                practitioner.IsActive,
                assignedDtos,
                leafSpecialties);
        }

        return new CurrentUserResponse(
            user.Id,
            user.Username,
            user.FullName,
            user.Email,
            user.Roles,
            user.IsActive,
            practitionerProfile);
    }
}
