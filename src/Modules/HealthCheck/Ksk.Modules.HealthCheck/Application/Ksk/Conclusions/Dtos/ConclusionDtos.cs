using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;

public sealed record ConclusionVersionDto(
    Guid Id,
    Guid ExamCaseId,
    short VersionNo,
    bool IsCurrent,
    Guid? SupersedesId,
    short? SuggestedClassification,
    short? FinalClassification,
    string? OverrideReason,
    string? CurrentDiseasesSummary,
    string? Recommendations,
    string? StructuredConclusionJson,
    string? AmendmentReason,
    string RuleEvaluationSnapshotJson,
    Guid ConcludedBy,
    string? ConcludedByName,
    string? ConcludedByLicenseNumber,
    Guid? ApprovedBy,
    string? ApprovedByName,
    DateTimeOffset ConcludedAt);

public sealed record ConclusionQueueItemDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string ExamMode,
    string PurposeType,
    string? ServicePackageName,
    string? CorporateContractCode,
    string Status,
    int CurrentVersionNo,
    short? CurrentFinalClassification,
    short? SuggestedClassification,
    bool IsClassificationApplicable,
    int AbnormalHighlightCount,
    bool AmendmentHasChanges,
    string? PendingAmendmentReason,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? ConcludedAt,
    int RowVersion);

public sealed record ConclusionReviewStationDto(
    Guid Id,
    Guid SpecialtyId,
    Guid? ParentSpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    string OrderSource,
    bool IsRequired,
    bool AllowExemption,
    string Status,
    string? ExemptionReason,
    string? SpecialtyConclusion,
    short? SpecialtyClassification,
    bool HasAbnormalFinding,
    Guid? PractitionerId,
    string? PractitionerName,
    string? PractitionerLicenseNumber,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<ClinicalParameterObservationDto> Parameters);

public sealed record ExamCaseConclusionReviewDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string PatientSnapshotJson,
    PatientDto LivePatient,
    string? GuardianSnapshotJson,
    string? PortraitImageUrl,
    Guid TemplateVersionId,
    string TemplateFormCode,
    string TemplateTitle,
    string ConclusionMode,
    Guid? ServicePackageId,
    string? ServicePackageName,
    Guid? CorporateContractId,
    string? CorporateContractCode,
    string? CorporateCompanyName,
    string ExamMode,
    string PurposeType,
    bool RequiresVitals,
    string? SubjectCategory,
    string? PaymentSource,
    string? ExamReason,
    string MedicalHistoryJson,
    DateTimeOffset? HistoryDeclaredAt,
    string BillingStatus,
    string Status,
    string? PendingAmendmentReason,
    Guid? AmendmentOpenedBy,
    DateTimeOffset? AmendmentOpenedAt,
    bool AmendmentHasChanges,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? ConcludedAt,
    DateOnly? ValidUntilDate,
    int RowVersion,
    VitalSignsDto? VitalSigns,
    IReadOnlyList<ConclusionReviewStationDto> Stations,
    IReadOnlyList<DiagnosticOrderSummaryDto> DiagnosticOrders,
    CaseReadinessDto Readiness,
    HealthClassificationEvaluationDto RuleEvaluation,
    IReadOnlyList<ConclusionVersionDto> ConclusionVersions);

public sealed record ExamCaseAuditLogDto(
    long Id,
    Guid ActorUserId,
    string[] ActorRoles,
    string Action,
    string EntitySchema,
    string EntityName,
    Guid EntityId,
    string? Reason,
    string? BeforeSnapshot,
    string? AfterSnapshot,
    string? TraceId,
    string? IpAddress,
    DateTimeOffset OccurredAt);

public sealed record PatientHistoryConclusionSummaryDto(
    Guid Id,
    short VersionNo,
    bool IsCurrent,
    Guid? SupersedesId,
    short? SuggestedClassification,
    short? FinalClassification,
    string? OverrideReason,
    string? CurrentDiseasesSummary,
    string? Recommendations,
    string? AmendmentReason,
    Guid ConcludedBy,
    string? ConcludedByName,
    DateTimeOffset ConcludedAt);

public sealed record PatientExamHistoryItemDto(
    Guid ExamCaseId,
    string CaseCode,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? ConcludedAt,
    DateOnly? ValidUntilDate,
    string ExamMode,
    string PurposeType,
    string Status,
    string? ServicePackageName,
    string? CorporateContractCode,
    string? HistoricalWorkplaceName,
    string? HistoricalAddress,
    decimal? Bmi,
    short? SystolicBp,
    short? DiastolicBp,
    short? FinalClassification,
    int ConclusionVersionCount,
    IReadOnlyList<string> AbnormalSummaries,
    IReadOnlyList<PatientHistoryConclusionSummaryDto> ConclusionVersions);

internal static class ConclusionMapper
{
    public static ConclusionVersionDto ToDto(
        ConclusionVersion version,
        IReadOnlyDictionary<Guid, PractitionerLookupDto> practitioners)
    {
        practitioners.TryGetValue(version.ConcludedBy, out var concludedBy);
        PractitionerLookupDto? approvedBy = null;
        if (version.ApprovedBy.HasValue)
        {
            practitioners.TryGetValue(version.ApprovedBy.Value, out approvedBy);
        }

        return new ConclusionVersionDto(
            version.Id,
            version.ExamCaseId,
            version.VersionNo,
            version.IsCurrent,
            version.SupersedesId,
            version.SuggestedClassification,
            version.FinalClassification,
            version.OverrideReason,
            version.CurrentDiseasesSummary,
            version.Recommendations,
            version.StructuredConclusionJson,
            version.AmendmentReason,
            version.RuleEvaluationSnapshotJson,
            version.ConcludedBy,
            concludedBy?.FullName,
            concludedBy?.LicenseNumber,
            version.ApprovedBy,
            approvedBy?.FullName,
            version.ConcludedAt);
    }

    public static ExamCaseAuditLogDto ToDto(AuditLog log) =>
        new(
            log.Id,
            log.ActorUserId,
            log.ActorRoles,
            log.Action,
            log.EntitySchema,
            log.EntityName,
            log.EntityId,
            log.Reason,
            log.BeforeSnapshot,
            log.AfterSnapshot,
            log.TraceId,
            log.IpAddress?.ToString(),
            log.OccurredAt);

    public static ConclusionReviewStationDto ToReviewStationDto(
        StationExecution station,
        SpecialtyLookupDto? specialty,
        PractitionerLookupDto? practitioner,
        IReadOnlyList<ClinicalParameterDef> specialtyParams)
    {
        var obsMap = station.Observations.ToDictionary(o => o.ParameterDefId);
        var paramDtos = specialtyParams
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.ParamCode)
            .Select(p =>
            {
                obsMap.TryGetValue(p.Id, out var obs);
                return new ClinicalParameterObservationDto(
                    p.Id,
                    p.ParamCode,
                    p.ParamName,
                    p.SubGroup,
                    p.DataType,
                    p.Unit,
                    p.EnumOptionsJson,
                    p.ValidMin,
                    p.ValidMax,
                    p.NormalMinMale,
                    p.NormalMaxMale,
                    p.NormalMinFemale,
                    p.NormalMaxFemale,
                    p.IsRequired,
                    p.ApplicableGender,
                    p.DisplayOrder,
                    obs?.Id,
                    obs?.ValueNumeric,
                    obs?.ValueText,
                    obs?.ValueBool,
                    obs?.ValueCode,
                    obs?.AbnormalFlag,
                    obs?.Note,
                    obs?.UpdatedAt);
            })
            .ToList();

        return new ConclusionReviewStationDto(
            station.Id,
            station.SpecialtyId,
            specialty?.ParentSpecialtyId,
            specialty?.Code ?? string.Empty,
            specialty?.Name ?? string.Empty,
            station.OrderSource,
            station.IsRequired,
            station.AllowExemption,
            station.Status,
            station.ExemptionReason,
            station.SpecialtyConclusion,
            station.SpecialtyClassification,
            station.HasAbnormalFinding,
            station.PractitionerId,
            practitioner?.FullName,
            practitioner?.LicenseNumber,
            station.CompletedAt,
            paramDtos);
    }
}
