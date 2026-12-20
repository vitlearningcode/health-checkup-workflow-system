using Ksk.SharedKernel.Results;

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

    public ICollection<ClinicalObservation> Observations { get; set; } = new List<ClinicalObservation>();

    public Result ApplyExamination(
        string targetStatus,
        string? specialtyConclusion,
        short? specialtyClassification,
        bool hasAbnormalFinding,
        Guid practitionerId,
        int expectedRowVersion,
        bool isAmendedCase,
        DateTimeOffset utcNow)
    {
        if (RowVersion != expectedRowVersion)
        {
            return Error.Conflict(
                "ClinicalStation.ConcurrencyConflict",
                "Kết quả trạm khám đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        if (Status == StationStatuses.Exempted)
        {
            return Error.Unprocessable(
                "ClinicalStation.Exempted",
                "Trạm khám đã được đánh dấu miễn khám. Vui lòng mở lại trạm trước khi nhập kết quả.");
        }

        if (Status == StationStatuses.Completed && !isAmendedCase)
        {
            return Error.Unprocessable(
                "ClinicalStation.AlreadyCompleted",
                "Trạm khám đã hoàn tất. Vui lòng mở lại trạm (reopen) trước khi chỉnh sửa kết quả.");
        }

        if (targetStatus is not (StationStatuses.InProgress or StationStatuses.Completed))
        {
            return Error.Validation(
                "ClinicalStation.InvalidTargetStatus",
                "Trạng thái lưu chỉ chấp nhận IN_PROGRESS (lưu nháp) hoặc COMPLETED (hoàn tất).");
        }

        Status = targetStatus;
        SpecialtyConclusion = string.IsNullOrWhiteSpace(specialtyConclusion) ? null : specialtyConclusion.Trim();
        SpecialtyClassification = specialtyClassification;
        HasAbnormalFinding = hasAbnormalFinding;
        PractitionerId = practitionerId;
        ExemptionReason = null;
        StartedAt ??= utcNow;
        CompletedAt = targetStatus == StationStatuses.Completed ? utcNow : null;
        UpdatedAt = utcNow;
        RowVersion++;

        return Result.Success();
    }

    public Result Exempt(
        string exemptionReason,
        Guid practitionerId,
        int? expectedRowVersion,
        DateTimeOffset utcNow)
    {
        if (expectedRowVersion.HasValue && RowVersion != expectedRowVersion.Value)
        {
            return Error.Conflict(
                "ClinicalStation.ConcurrencyConflict",
                "Trạm khám đã được cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        if (!AllowExemption)
        {
            return Error.Unprocessable(
                "ClinicalStation.ExemptionNotAllowed",
                "Trạm chuyên khoa này không cho phép miễn khám theo cấu hình gói/biểu mẫu.");
        }

        var trimmedReason = exemptionReason.Trim();
        if (trimmedReason.Length < 5)
        {
            return Error.Validation(
                "ClinicalStation.InvalidExemptionReason",
                "Lý do miễn khám phải có tối thiểu 5 ký tự.");
        }

        Status = StationStatuses.Exempted;
        ExemptionReason = trimmedReason;
        SpecialtyConclusion = null;
        SpecialtyClassification = null;
        HasAbnormalFinding = false;
        PractitionerId = practitionerId;
        StartedAt ??= utcNow;
        CompletedAt = utcNow;
        UpdatedAt = utcNow;
        RowVersion++;

        return Result.Success();
    }

    public Result Reopen(
        int? expectedRowVersion,
        DateTimeOffset utcNow)
    {
        if (expectedRowVersion.HasValue && RowVersion != expectedRowVersion.Value)
        {
            return Error.Conflict(
                "ClinicalStation.ConcurrencyConflict",
                "Trạm khám đã được cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        if (Status is not (StationStatuses.Completed or StationStatuses.Exempted))
        {
            return Error.Unprocessable(
                "ClinicalStation.CannotReopen",
                $"Chỉ cho phép mở lại trạm khám khi đang ở trạng thái COMPLETED hoặc EXEMPTED (hiện tại: '{Status}').");
        }

        Status = StationStatuses.InProgress;
        ExemptionReason = null;
        CompletedAt = null;
        StartedAt ??= utcNow;
        UpdatedAt = utcNow;
        RowVersion++;

        return Result.Success();
    }
}
