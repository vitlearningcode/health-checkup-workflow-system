namespace Ksk.Modules.Iam.Application.Auth.Dtos;

public sealed record AssignedSpecialtyDto(
    Guid SpecialtyId,
    string Code,
    string Name,
    bool IsLeaf,
    string AssignmentDecisionNo,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record AuthorizedLeafSpecialtyDto(
    Guid SpecialtyId,
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    short DisplayOrder);

public sealed record PractitionerProfileDto(
    Guid PractitionerId,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly LicenseIssuedDate,
    DateOnly? LicenseExpiryDate,
    bool IsLicenseValid,
    bool CanConcludeKsk,
    string? SignatureImageUrl,
    bool IsActive,
    IReadOnlyList<AssignedSpecialtyDto> AssignedSpecialties,
    IReadOnlyList<AuthorizedLeafSpecialtyDto> AuthorizedLeafSpecialties);

public sealed record CurrentUserResponse(
    Guid Id,
    string Username,
    string FullName,
    string? Email,
    IReadOnlyList<string> Roles,
    bool IsActive,
    PractitionerProfileDto? Practitioner);

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    CurrentUserResponse User);
