namespace Ksk.Modules.HealthCheck.Contracts;

/// <summary>
/// Cross-module clinical projection of <c>ksk.exam_cases</c> and patient demographics
/// consumed by <c>Ksk.Modules.Diagnostics</c> without cross-schema foreign keys.
/// </summary>
public sealed record ExamCaseClinicalSnapshotDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string? PhoneNumber,
    string ExamMode,
    string PurposeType,
    string Status,
    bool AmendmentHasChanges,
    DateTimeOffset RegisteredAt);
