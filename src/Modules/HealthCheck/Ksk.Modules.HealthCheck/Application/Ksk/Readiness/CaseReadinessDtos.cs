using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Readiness;

public sealed record MissingStationReadinessDto(
    Guid StationId,
    Guid SpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    string Status);

public sealed record MissingDiagnosticReadinessDto(
    Guid OrderId,
    Guid DiagnosticServiceId,
    string ServiceCode,
    string ServiceName,
    string Status);

public sealed record CaseReadinessDto(
    Guid ExamCaseId,
    string CaseCode,
    string CaseStatus,
    bool IsReady,
    bool RequiresVitals,
    bool HasValidVitalSigns,
    bool MissingVitals,
    int TotalRequiredStations,
    int CompletedOrExemptedRequiredStations,
    IReadOnlyList<MissingStationReadinessDto> MissingStations,
    int TotalRequiredDiagnostics,
    int ResultedRequiredDiagnostics,
    IReadOnlyList<MissingDiagnosticReadinessDto> MissingDiagnostics,
    IReadOnlyList<string> MissingSummary);

public sealed record ExamCaseReadinessEvaluationDto(
    CaseReadinessDto Readiness,
    HealthClassificationEvaluationDto RuleEvaluation);
