namespace Ksk.Modules.Iam.Domain.Entities;

/// <summary>
/// Maps to <c>iam.practitioner_specialties</c>.
/// </summary>
public sealed class PractitionerSpecialty
{
    public Guid Id { get; set; }

    public Guid PractitionerId { get; set; }

    public Guid SpecialtyId { get; set; }

    public string AssignmentDecisionNo { get; set; } = string.Empty;

    public DateOnly EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    public bool IsActive { get; set; } = true;

    public Practitioner Practitioner { get; set; } = null!;

    public Specialty Specialty { get; set; } = null!;
}
