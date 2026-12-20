using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.clinical_observations</c>.
/// Stores exactly one typed value column matching the referenced <see cref="ClinicalParameterDef.DataType"/>.
/// </summary>
public sealed class ClinicalObservation
{
    public Guid Id { get; set; }

    public Guid StationExecutionId { get; set; }

    public Guid ParameterDefId { get; set; }

    public decimal? ValueNumeric { get; set; }

    public string? ValueText { get; set; }

    public bool? ValueBool { get; set; }

    public string? ValueCode { get; set; }

    public string AbnormalFlag { get; set; } = ClinicalAbnormalFlags.Normal;

    public string? Note { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public StationExecution StationExecution { get; set; } = null!;

    public ClinicalParameterDef ParameterDef { get; set; } = null!;
}
