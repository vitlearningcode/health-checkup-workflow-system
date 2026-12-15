namespace Ksk.Modules.Iam.Domain.Entities;

/// <summary>
/// Maps to <c>iam.practitioners</c>.
/// </summary>
public sealed class Practitioner
{
    public Guid Id { get; set; }

    public Guid? UserAccountId { get; set; }

    public string PractitionerCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string ProfessionalTitle { get; set; } = string.Empty;

    public string LicenseNumber { get; set; } = string.Empty;

    public DateOnly LicenseIssuedDate { get; set; }

    public DateOnly? LicenseExpiryDate { get; set; }

    public bool CanConcludeKsk { get; set; }

    public string? SignatureImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public UserAccount? UserAccount { get; set; }

    public ICollection<PractitionerSpecialty> PractitionerSpecialties { get; set; } = new List<PractitionerSpecialty>();
}
