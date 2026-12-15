namespace Ksk.Modules.Diagnostics.Domain.Entities;

/// <summary>
/// Maps to <c>diagnostics.diagnostic_services</c> (0 Cross-Schema FK).
/// </summary>
public sealed class DiagnosticService
{
    public Guid Id { get; set; }

    public string ServiceCode { get; set; } = string.Empty;

    public string ServiceName { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string ResultDataType { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public decimal? RefMinMale { get; set; }

    public decimal? RefMaxMale { get; set; }

    public decimal? RefMinFemale { get; set; }

    public decimal? RefMaxFemale { get; set; }

    public string? RefTextNormal { get; set; }

    public decimal DefaultPrice { get; set; }

    public bool IsActive { get; set; } = true;
}
