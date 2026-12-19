namespace Ksk.Modules.HealthCheck.Contracts;

/// <summary>
/// Summary of an individual <c>REGISTERED</c> / <c>UNPAID</c> exam case awaiting Upfront Intake Billing confirmation.
/// </summary>
public sealed record PendingBillingCaseDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string? PhoneNumber,
    string PurposeType,
    Guid? ServicePackageId,
    string? ServicePackageName,
    decimal PackagePriceSnapshot,
    decimal ExtraStationsAmount,
    decimal ExtraDiagnosticsAmount,
    decimal TotalAmount,
    DateTimeOffset RegisteredAt);

/// <summary>
/// Case billing snapshot used by <c>Ksk.Modules.Billing</c> before confirming gatekeeping payment.
/// </summary>
public sealed record ExamCaseBillingSnapshotDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    string ExamMode,
    string PurposeType,
    string Status,
    string BillingStatus,
    decimal PackagePriceSnapshot,
    decimal ExtraStationsAmount,
    decimal ExtraDiagnosticsAmount,
    decimal TotalAmount);
