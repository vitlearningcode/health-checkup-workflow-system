namespace Ksk.Modules.Diagnostics.Contracts;

/// <summary>
/// Single diagnostic item requested during initial case reception or batch commit.
/// </summary>
public sealed record CreateInitialOrderItemRequest(
    Guid DiagnosticServiceId,
    string OrderSource,
    bool IsRequired = true,
    decimal? PriceSnapshotOverride = null);

/// <summary>
/// Batch creation request for spawning initial <c>diagnostics.diagnostic_orders</c> rows.
/// </summary>
public sealed record CreateInitialDiagnosticOrdersRequest(
    Guid ExamCaseId,
    string PatientGender,
    Guid OrderedByUserId,
    IReadOnlyList<CreateInitialOrderItemRequest> Items);

/// <summary>
/// Cross-module summary projection of <c>diagnostics.diagnostic_orders</c>.
/// </summary>
public sealed record DiagnosticOrderSummaryDto(
    Guid Id,
    Guid ExamCaseId,
    Guid? OrderedFromStationId,
    Guid DiagnosticServiceId,
    string ServiceCode,
    string Category,
    string ServiceNameSnapshot,
    decimal PriceSnapshot,
    string? UnitSnapshot,
    string? RefRangeSnapshot,
    string OrderSource,
    bool IsRequired,
    string Status,
    decimal? ResultNumeric,
    string? ResultText,
    string? ResultDetailsJson,
    string AbnormalFlag,
    string? AttachmentUrl,
    Guid OrderedBy,
    DateTimeOffset OrderedAt,
    Guid? ResultedBy,
    DateTimeOffset? ResultedAt);
