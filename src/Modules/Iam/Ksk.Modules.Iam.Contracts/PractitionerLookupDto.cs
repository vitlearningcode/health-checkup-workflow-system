namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Cross-module read-only projection of <c>iam.practitioners</c>.
/// </summary>
public sealed record PractitionerLookupDto(
    Guid Id,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber);
