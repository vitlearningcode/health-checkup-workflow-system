namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.station_executions</c>.
/// Keeps <see cref="SpecialtyId"/>, <see cref="OrderedBy"/>, and <see cref="PractitionerId"/>
/// strictly as scalar <see cref="Guid"/> keys (zero EF Core FKs to <c>iam</c>).
/// </summary>
public sealed class StationExecution
{
    public Guid Id { get; set; }

    public Guid ExamCaseId { get; set; }

    public Guid SpecialtyId { get; set; }

    public string OrderSource { get; set; } = StationOrderSources.PackageMandatory;

    public decimal PriceSnapshot { get; set; }

    public bool IsRequired { get; set; } = true;

    public bool AllowExemption { get; set; }

    public string Status { get; set; } = StationStatuses.Pending;

    public string? ExemptionReason { get; set; }

    public string? SpecialtyConclusion { get; set; }

    public short? SpecialtyClassification { get; set; }

    public bool HasAbnormalFinding { get; set; }

    public Guid OrderedBy { get; set; }

    public DateTimeOffset OrderedAt { get; set; }

    public Guid? PractitionerId { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int RowVersion { get; set; } = 1;

    public ExamCase ExamCase { get; set; } = null!;
}
