using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.exam_cases</c>.
/// Keeps <see cref="RegisteredBy"/> and <see cref="AmendmentOpenedBy"/> as scalar <see cref="Guid"/> keys
/// with zero EF Core foreign keys to <c>iam</c>.
/// </summary>
public sealed class ExamCase
{
    public Guid Id { get; set; }

    public string CaseCode { get; set; } = string.Empty;

    public Guid PatientId { get; set; }

    public string PatientSnapshotJson { get; set; } = "{}";

    public string? GuardianSnapshotJson { get; set; }

    public string? PortraitImageUrl { get; set; }

    public Guid TemplateVersionId { get; set; }

    public Guid? ServicePackageId { get; set; }

    public Guid? CorporateContractId { get; set; }

    public string ExamMode { get; set; } = ExamModes.Individual;

    public string PurposeType { get; set; } = string.Empty;

    public bool RequiresVitals { get; set; } = true;

    public string? SubjectCategory { get; set; }

    public string? PaymentSource { get; set; }

    public string? ExamReason { get; set; }

    public string MedicalHistoryJson { get; set; } = "{}";

    public DateTimeOffset? HistoryDeclaredAt { get; set; }

    public bool ConsentAccepted { get; set; } = true;

    public decimal PackagePriceSnapshot { get; set; }

    public string BillingStatus { get; set; } = CaseBillingStatuses.Unpaid;

    public string Status { get; set; } = ExamCaseStatuses.Registered;

    public string? CancelReason { get; set; }

    public string? PendingAmendmentReason { get; set; }

    public Guid? AmendmentOpenedBy { get; set; }

    public DateTimeOffset? AmendmentOpenedAt { get; set; }

    public bool AmendmentHasChanges { get; set; }

    public Guid RegisteredBy { get; set; }

    public DateTimeOffset RegisteredAt { get; set; }

    public DateTimeOffset? ConcludedAt { get; set; }

    public DateOnly? ValidUntilDate { get; set; }

    public int RowVersion { get; set; } = 1;

    public Patient Patient { get; set; } = null!;

    public ExamTemplateVersion TemplateVersion { get; set; } = null!;

    public ServicePackage? ServicePackage { get; set; }

    public CorporateContract? CorporateContract { get; set; }

    public VitalSign? VitalSign { get; set; }

    public ICollection<StationExecution> Stations { get; set; } = new List<StationExecution>();

    public ICollection<ConclusionVersion> ConclusionVersions { get; set; } = new List<ConclusionVersion>();

    public Result EnsureEditableForVitals()
    {
        if (Status is ExamCaseStatuses.InProgress or ExamCaseStatuses.Amended)
        {
            return Result.Success();
        }

        return Error.Unprocessable(
            "VitalSigns.InvalidCaseStatus",
            $"Chỉ cho phép đo hoặc cập nhật sinh hiệu khi hồ sơ ở trạng thái IN_PROGRESS hoặc AMENDED (hiện tại: '{Status}').");
    }

    public Result EnsureEditableForClinicalExam()
    {
        if (Status is ExamCaseStatuses.InProgress or ExamCaseStatuses.ReadyForConclusion or ExamCaseStatuses.Amended)
        {
            return Result.Success();
        }

        return Error.Unprocessable(
            "ExamCase.InvalidClinicalStatus",
            $"Không thể thực hiện thao tác lâm sàng khi hồ sơ ở trạng thái '{Status}'.");
    }

    public void MarkAmendmentChanged()
    {
        if (Status == ExamCaseStatuses.Amended && !AmendmentHasChanges)
        {
            AmendmentHasChanges = true;
            RowVersion++;
        }
    }

    public void RollbackReadyToInProgress()
    {
        if (Status == ExamCaseStatuses.ReadyForConclusion)
        {
            Status = ExamCaseStatuses.InProgress;
            RowVersion++;
        }
    }

    public void ApplyReadinessEvaluation(bool isReady)
    {
        if (Status is not (ExamCaseStatuses.InProgress or ExamCaseStatuses.ReadyForConclusion))
        {
            return;
        }

        if (isReady && Status == ExamCaseStatuses.InProgress)
        {
            Status = ExamCaseStatuses.ReadyForConclusion;
            RowVersion++;
        }
        else if (!isReady && Status == ExamCaseStatuses.ReadyForConclusion)
        {
            Status = ExamCaseStatuses.InProgress;
            RowVersion++;
        }
    }

    public void SyncClinicalReadiness(
        bool hasVitalSign,
        ICollection<StationExecution> stations,
        IReadOnlyCollection<(bool IsRequired, string Status)> diagnosticOrders)
    {
        if (Status is not (ExamCaseStatuses.InProgress or ExamCaseStatuses.ReadyForConclusion))
        {
            return;
        }

        var vitalsOk = !RequiresVitals || hasVitalSign;
        var stationsOk = stations
            .Where(s => s.IsRequired)
            .All(s => s.Status is StationStatuses.Completed or StationStatuses.Exempted);

        var activeDiagnostics = diagnosticOrders
            .Where(d => d.Status != "CANCELLED")
            .ToList();

        var diagnosticsOk = activeDiagnostics
            .Where(d => d.IsRequired)
            .All(d => d.Status == "RESULTED");

        var hasAnyWork = hasVitalSign || stations.Count > 0 || activeDiagnostics.Count > 0;
        var isReady = vitalsOk && stationsOk && diagnosticsOk && hasAnyWork;

        ApplyReadinessEvaluation(isReady);
    }

    public Result UnlockAfterGatekeepingPayment()
    {
        if (Status == ExamCaseStatuses.Cancelled)
        {
            return Error.Unprocessable(
                "ExamCase.Cancelled",
                "Hồ sơ khám đã bị hủy, không thể xác nhận thu phí.");
        }

        if (ExamMode != ExamModes.Individual || BillingStatus == CaseBillingStatuses.ContractDebt)
        {
            return Error.Unprocessable(
                "ExamCase.CorporateDebtMode",
                "Hồ sơ khám đoàn theo hợp đồng không thu phí cổng vào tại quầy thu ngân.");
        }

        if (BillingStatus == CaseBillingStatuses.Paid)
        {
            return Error.Conflict(
                "ExamCase.AlreadyPaid",
                "Hồ sơ khám này đã được xác nhận thanh toán trước đó.");
        }

        if (Status != ExamCaseStatuses.Registered)
        {
            return Error.Unprocessable(
                "ExamCase.InvalidStatusForPayment",
                $"Chỉ cho phép mở khóa thu phí cổng vào khi hồ sơ ở trạng thái REGISTERED (hiện tại: {Status}).");
        }

        BillingStatus = CaseBillingStatuses.Paid;
        Status = ExamCaseStatuses.InProgress;
        RowVersion++;

        return Result.Success();
    }

    public Result ValidateCanCheckInCorporate()
    {
        if (ExamMode != ExamModes.CorporateBatch)
        {
            return Error.Unprocessable(
                "ExamCase.NotCorporateBatch",
                $"Hồ sơ '{CaseCode}' là khám cá nhân, không sử dụng quầy Check-in khám đoàn.");
        }

        if (Status == ExamCaseStatuses.Cancelled)
        {
            return Error.Unprocessable(
                "ExamCase.Cancelled",
                $"Hồ sơ '{CaseCode}' đã bị hủy, không thể Check-in.");
        }

        if (Status != ExamCaseStatuses.Registered)
        {
            return Error.Conflict(
                "ExamCase.AlreadyCheckedIn",
                $"Hồ sơ '{CaseCode}' đã được Check-in trước đó (trạng thái hiện tại: '{Status}').");
        }

        if (BillingStatus != CaseBillingStatuses.ContractDebt)
        {
            return Error.Unprocessable(
                "ExamCase.InvalidBillingStatus",
                $"Hồ sơ khám đoàn '{CaseCode}' phải có trạng thái công nợ CONTRACT_DEBT (hiện tại: '{BillingStatus}').");
        }

        return Result.Success();
    }

    public Result CheckInCorporate(string medicalHistoryJson, DateTimeOffset declaredAt, string? portraitImageUrl)
    {
        var check = ValidateCanCheckInCorporate();
        if (check.IsFailure)
        {
            return check;
        }

        MedicalHistoryJson = medicalHistoryJson;
        HistoryDeclaredAt = declaredAt;
        if (!string.IsNullOrWhiteSpace(portraitImageUrl))
        {
            PortraitImageUrl = portraitImageUrl.Trim();
        }

        Status = ExamCaseStatuses.InProgress;
        RowVersion++;

        return Result.Success();
    }

    public Result Cancel(string cancelReason)
    {
        var trimmedReason = cancelReason.Trim();
        if (trimmedReason.Length < 5)
        {
            return Error.Validation(
                "ExamCase.InvalidCancelReason",
                "Lý do hủy hồ sơ khám phải có tối thiểu 5 ký tự.");
        }

        if (Status == ExamCaseStatuses.Cancelled)
        {
            return Error.Conflict(
                "ExamCase.AlreadyCancelled",
                "Hồ sơ khám đã được hủy trước đó.");
        }

        if (Status is not (ExamCaseStatuses.Registered or ExamCaseStatuses.InProgress))
        {
            return Error.Unprocessable(
                "ExamCase.CannotCancelInCurrentStatus",
                $"Không thể hủy hồ sơ khám khi đang ở trạng thái '{Status}'. Chỉ cho phép hủy khi REGISTERED hoặc IN_PROGRESS.");
        }

        Status = ExamCaseStatuses.Cancelled;
        CancelReason = trimmedReason;
        RowVersion++;

        return Result.Success();
    }

    public Result LockWithConclusion(
        string? refreshedPatientSnapshotJson,
        DateTimeOffset concludedAt,
        DateOnly? validUntilDate,
        int expectedRowVersion)
    {
        if (RowVersion != expectedRowVersion)
        {
            return Error.Conflict(
                "ExamCase.ConcurrencyConflict",
                "Hồ sơ khám đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        if (Status is not (ExamCaseStatuses.ReadyForConclusion or ExamCaseStatuses.Amended))
        {
            return Error.Unprocessable(
                "ExamCase.InvalidStatusForConclusion",
                $"Chỉ cho phép ký kết luận khi hồ sơ ở trạng thái READY_FOR_CONCLUSION hoặc AMENDED (hiện tại: '{Status}').");
        }

        // Refresh patient snapshot right before locking v1; keep frozen permanently after v1.
        if (Status == ExamCaseStatuses.ReadyForConclusion && !string.IsNullOrWhiteSpace(refreshedPatientSnapshotJson))
        {
            PatientSnapshotJson = refreshedPatientSnapshotJson;
        }

        Status = ExamCaseStatuses.ConcludedLocked;
        ConcludedAt = concludedAt;
        ValidUntilDate = validUntilDate;
        PendingAmendmentReason = null;
        AmendmentOpenedBy = null;
        AmendmentOpenedAt = null;
        AmendmentHasChanges = false;
        RowVersion++;

        return Result.Success();
    }

    public Result OpenForAmendment(
        string amendmentReason,
        Guid openedByUserId,
        DateTimeOffset openedAt,
        int? expectedRowVersion)
    {
        if (expectedRowVersion.HasValue && RowVersion != expectedRowVersion.Value)
        {
            return Error.Conflict(
                "ExamCase.ConcurrencyConflict",
                "Hồ sơ khám đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        if (Status != ExamCaseStatuses.ConcludedLocked)
        {
            return Error.Unprocessable(
                "ExamCase.CannotAmendInCurrentStatus",
                $"Chỉ cho phép mở đính chính trên hồ sơ đang khóa kết luận CONCLUDED_LOCKED (hiện tại: '{Status}').");
        }

        var trimmedReason = amendmentReason.Trim();
        if (trimmedReason.Length < 10)
        {
            return Error.Validation(
                "ExamCase.InvalidAmendmentReason",
                "Lý do mở đính chính phải có tối thiểu 10 ký tự.");
        }

        Status = ExamCaseStatuses.Amended;
        PendingAmendmentReason = trimmedReason;
        AmendmentOpenedBy = openedByUserId;
        AmendmentOpenedAt = openedAt;
        AmendmentHasChanges = false;
        RowVersion++;

        return Result.Success();
    }
}
