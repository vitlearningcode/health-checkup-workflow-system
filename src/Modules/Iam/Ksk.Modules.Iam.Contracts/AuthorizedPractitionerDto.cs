namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Represents a practitioner verified for active clinical practice license (GPHN/CCHN).
/// </summary>
public sealed record AuthorizedPractitionerDto(
    Guid PractitionerId,
    Guid UserAccountId,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly? LicenseExpiryDate,
    bool CanConcludeKsk);
