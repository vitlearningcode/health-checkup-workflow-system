namespace Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

/// <summary>
/// Maps to <c>catalog.clinical_parameter_defs</c>.
/// Keeps <see cref="SpecialtyId"/> as a scalar <see cref="Guid"/> with no cross-module navigation property to <c>iam</c>.
/// </summary>
public sealed class ClinicalParameterDef
{
    public Guid Id { get; set; }

    public Guid TemplateVersionId { get; set; }

    public Guid SpecialtyId { get; set; }

    public string ParamCode { get; set; } = string.Empty;

    public string ParamName { get; set; } = string.Empty;

    public string? SubGroup { get; set; }

    public string DataType { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public string? EnumOptionsJson { get; set; }

    public decimal? ValidMin { get; set; }

    public decimal? ValidMax { get; set; }

    public decimal? NormalMinMale { get; set; }

    public decimal? NormalMaxMale { get; set; }

    public decimal? NormalMinFemale { get; set; }

    public decimal? NormalMaxFemale { get; set; }

    public bool IsRequired { get; set; } = true;

    public string ApplicableGender { get; set; } = ApplicableGenders.All;

    public short DisplayOrder { get; set; }

    public ExamTemplateVersion TemplateVersion { get; set; } = null!;
}
