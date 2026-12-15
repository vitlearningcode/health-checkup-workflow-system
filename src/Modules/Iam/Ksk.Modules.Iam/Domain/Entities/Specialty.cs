namespace Ksk.Modules.Iam.Domain.Entities;

/// <summary>
/// Maps to <c>iam.specialties</c> (2-level hierarchy: parent group or leaf clinical specialty).
/// </summary>
public sealed class Specialty
{
    public Guid Id { get; set; }

    public Guid? ParentSpecialtyId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsLeaf { get; set; } = true;

    public decimal DefaultPrice { get; set; }

    public short DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public Specialty? ParentSpecialty { get; set; }

    public ICollection<Specialty> ChildSpecialties { get; set; } = new List<Specialty>();
}
