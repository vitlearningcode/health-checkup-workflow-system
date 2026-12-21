using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;

public sealed record ClinicalStationQueueItemDto(
    Guid StationId,
    Guid ExamCaseId,
    string CaseCode,
    string CaseStatus,
    string PurposeType,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    Guid SpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    Guid? ParentSpecialtyId,
    string OrderSource,
    bool IsRequired,
    bool AllowExemption,
    string StationStatus,
    short? SpecialtyClassification,
    bool HasAbnormalFinding,
    Guid? PractitionerId,
    string? PractitionerName,
    DateTimeOffset OrderedAt,
    DateTimeOffset? CompletedAt,
    int RowVersion);

public sealed record ClinicalParameterObservationDto(
    Guid ParameterDefId,
    string ParamCode,
    string ParamName,
    string? SubGroup,
    string DataType,
    string? Unit,
    string? EnumOptionsJson,
    decimal? ValidMin,
    decimal? ValidMax,
    decimal? NormalMinMale,
    decimal? NormalMaxMale,
    decimal? NormalMinFemale,
    decimal? NormalMaxFemale,
    bool IsRequired,
    string ApplicableGender,
    short DisplayOrder,
    Guid? ObservationId,
    decimal? ValueNumeric,
    string? ValueText,
    bool? ValueBool,
    string? ValueCode,
    string? AbnormalFlag,
    string? Note,
    DateTimeOffset? UpdatedAt);

public sealed record ClinicalStationDetailDto(
    Guid StationId,
    Guid ExamCaseId,
    string CaseCode,
    string CaseStatus,
    string PurposeType,
    Guid TemplateVersionId,
    string TemplateFormCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string MedicalHistoryJson,
    VitalSignsDto? VitalSigns,
    Guid SpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    Guid? ParentSpecialtyId,
    string OrderSource,
    decimal PriceSnapshot,
    bool IsRequired,
    bool AllowExemption,
    string Status,
    string? ExemptionReason,
    string? SpecialtyConclusion,
    short? SpecialtyClassification,
    bool HasAbnormalFinding,
    Guid OrderedBy,
    DateTimeOffset OrderedAt,
    Guid? PractitionerId,
    string? PractitionerCode,
    string? PractitionerName,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset UpdatedAt,
    int RowVersion,
    IReadOnlyList<ClinicalParameterObservationDto> Parameters);

internal static class ClinicalStationMapper
{
    public static ClinicalStationDetailDto ToDetailDto(
        ExamCase examCase,
        StationExecution station,
        SpecialtyLookupDto? specialty,
        PractitionerLookupDto? practitioner,
        IReadOnlyList<ClinicalParameterDef> parameterDefs)
    {
        var obsMap = station.Observations.ToDictionary(o => o.ParameterDefId);

        var paramDtos = parameterDefs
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

        return new ClinicalStationDetailDto(
            station.Id,
            examCase.Id,
            examCase.CaseCode,
            examCase.Status,
            examCase.PurposeType,
            examCase.TemplateVersionId,
            examCase.TemplateVersion.FormCode,
            examCase.PatientId,
            examCase.Patient.FullName,
            examCase.Patient.CitizenId,
            examCase.Patient.DateOfBirth,
            examCase.Patient.Gender,
            examCase.MedicalHistoryJson,
            examCase.VitalSign is null ? null : VitalSignsMapper.ToDto(examCase.VitalSign),
            station.SpecialtyId,
            specialty?.Code ?? string.Empty,
            specialty?.Name ?? string.Empty,
            specialty?.ParentSpecialtyId,
            station.OrderSource,
            station.PriceSnapshot,
            station.IsRequired,
            station.AllowExemption,
            station.Status,
            station.ExemptionReason,
            station.SpecialtyConclusion,
            station.SpecialtyClassification,
            station.HasAbnormalFinding,
            station.OrderedBy,
            station.OrderedAt,
            station.PractitionerId,
            practitioner?.PractitionerCode,
            practitioner?.FullName,
            station.StartedAt,
            station.CompletedAt,
            station.UpdatedAt,
            station.RowVersion,
            paramDtos);
    }
}
