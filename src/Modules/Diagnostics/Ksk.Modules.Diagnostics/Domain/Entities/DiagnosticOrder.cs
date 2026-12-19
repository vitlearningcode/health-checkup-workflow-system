namespace Ksk.Modules.Diagnostics.Domain.Entities;

/// <summary>
/// Maps to <c>diagnostics.diagnostic_orders</c>.
/// Keeps <see cref="ExamCaseId"/>, <see cref="OrderedFromStationId"/>, <see cref="OrderedBy"/>,
/// and <see cref="ResultedBy"/> strictly as scalar identifiers (0 Cross-Schema FK).
/// </summary>
public sealed class DiagnosticOrder
{
    public Guid Id { get; set; }

    public Guid ExamCaseId { get; set; }

    public Guid? OrderedFromStationId { get; set; }

    public Guid DiagnosticServiceId { get; set; }

    public string ServiceNameSnapshot { get; set; } = string.Empty;

    public decimal PriceSnapshot { get; set; }

    public string? UnitSnapshot { get; set; }

    public string? RefRangeSnapshot { get; set; }

    public string OrderSource { get; set; } = DiagnosticOrderSources.PackageMandatory;

    public bool IsRequired { get; set; } = true;

    public string Status { get; set; } = DiagnosticOrderStatuses.Ordered;

    public decimal? ResultNumeric { get; set; }

    public string? ResultText { get; set; }

    public string? ResultDetailsJson { get; set; }

    public string AbnormalFlag { get; set; } = DiagnosticAbnormalFlags.Normal;

    public string? AttachmentUrl { get; set; }

    public Guid OrderedBy { get; set; }

    public DateTimeOffset OrderedAt { get; set; }

    public Guid? ResultedBy { get; set; }

    public DateTimeOffset? ResultedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int RowVersion { get; set; } = 1;

    public DiagnosticService? DiagnosticService { get; set; }

    public void Cancel(DateTimeOffset utcNow)
    {
        if (Status != DiagnosticOrderStatuses.Ordered)
        {
            return;
        }

        Status = DiagnosticOrderStatuses.Cancelled;
        UpdatedAt = utcNow;
        RowVersion++;
    }
}
