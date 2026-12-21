namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to immutable compliance table <c>ksk.conclusion_versions</c>.
/// Keeps <see cref="ConcludedBy"/> and <see cref="ApprovedBy"/> as scalar <see cref="Guid"/> keys
/// with zero cross-schema EF Core foreign keys to <c>iam</c>.
/// </summary>
public sealed class ConclusionVersion
{
    public Guid Id { get; set; }

    public Guid ExamCaseId { get; set; }

    public short VersionNo { get; set; }

    public bool IsCurrent { get; set; } = true;

    public Guid? SupersedesId { get; set; }

    public short? SuggestedClassification { get; set; }

    public short? FinalClassification { get; set; }

    public string? OverrideReason { get; set; }

    public string? CurrentDiseasesSummary { get; set; }

    public string? Recommendations { get; set; }

    public string? StructuredConclusionJson { get; set; }

    public string? AmendmentReason { get; set; }

    public string RuleEvaluationSnapshotJson { get; set; } = "{}";

    public Guid ConcludedBy { get; set; }

    public Guid? ApprovedBy { get; set; }

    public DateTimeOffset ConcludedAt { get; set; }

    public ExamCase ExamCase { get; set; } = null!;

    public ConclusionVersion? SupersedesVersion { get; set; }
}
