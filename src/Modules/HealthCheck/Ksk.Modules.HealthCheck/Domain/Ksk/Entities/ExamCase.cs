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
}
