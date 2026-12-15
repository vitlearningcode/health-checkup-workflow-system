using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Application.Practitioners.Dtos;

public sealed record PractitionerSpecialtyAssignmentDto(
    Guid Id,
    Guid PractitionerId,
    Guid SpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    bool SpecialtyIsLeaf,
    string AssignmentDecisionNo,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive)
{
    internal static PractitionerSpecialtyAssignmentDto FromEntity(PractitionerSpecialty assignment) =>
        new(
            assignment.Id,
            assignment.PractitionerId,
            assignment.SpecialtyId,
            assignment.Specialty.Code,
            assignment.Specialty.Name,
            assignment.Specialty.IsLeaf,
            assignment.AssignmentDecisionNo,
            assignment.EffectiveFrom,
            assignment.EffectiveTo,
            assignment.IsActive);
}

public sealed record PractitionerDto(
    Guid Id,
    Guid? UserAccountId,
    string? Username,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly LicenseIssuedDate,
    DateOnly? LicenseExpiryDate,
    bool CanConcludeKsk,
    string? SignatureImageUrl,
    bool IsActive,
    IReadOnlyList<PractitionerSpecialtyAssignmentDto> Specialties)
{
    internal static PractitionerDto FromEntity(Practitioner practitioner) =>
        new(
            practitioner.Id,
            practitioner.UserAccountId,
            practitioner.UserAccount?.Username,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber,
            practitioner.LicenseIssuedDate,
            practitioner.LicenseExpiryDate,
            practitioner.CanConcludeKsk,
            practitioner.SignatureImageUrl,
            practitioner.IsActive,
            practitioner.PractitionerSpecialties
                .Where(ps => ps.Specialty is not null)
                .OrderBy(ps => ps.Specialty.DisplayOrder)
                .ThenByDescending(ps => ps.EffectiveFrom)
                .Select(PractitionerSpecialtyAssignmentDto.FromEntity)
                .ToList());
}
