namespace Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

/// <summary>
/// Maps to <c>catalog.exam_template_versions</c>.
/// </summary>
public sealed class ExamTemplateVersion
{
    public Guid Id { get; set; }

    public string FormCode { get; set; } = string.Empty;

    public short VersionNo { get; set; }

    public string Title { get; set; } = string.Empty;

    public string LegalBasis { get; set; } = string.Empty;

    public short MinAgeYears { get; set; }

    public short? MaxAgeYears { get; set; }

    public string ConclusionMode { get; set; } = string.Empty;

    public DateOnly EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    public string Status { get; set; } = Catalog.TemplateStatuses.Draft;

    public ICollection<ClinicalParameterDef> Parameters { get; set; } = new List<ClinicalParameterDef>();
}
