using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;

public sealed record VitalSignsDto(
    Guid Id,
    Guid ExamCaseId,
    decimal? HeightCm,
    decimal? WeightKg,
    decimal? Bmi,
    short? PulseRate,
    short? SystolicBp,
    short? DiastolicBp,
    short? RespiratoryRate,
    decimal? TemperatureC,
    short? PhysicalClassification,
    string? ExtraMetricsJson,
    Guid RecordedBy,
    string? RecordedByCode,
    string? RecordedByName,
    DateTimeOffset RecordedAt,
    DateTimeOffset UpdatedAt,
    int RowVersion);

public sealed record VitalSignsQueueItemDto(
    Guid ExamCaseId,
    string CaseCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string PurposeType,
    string? ServicePackageName,
    string CaseStatus,
    bool RequiresVitals,
    bool IsMeasured,
    VitalSignsDto? VitalSigns,
    DateTimeOffset RegisteredAt);

internal static class VitalSignsMapper
{
    public static VitalSignsDto ToDto(
        VitalSign entity,
        PractitionerLookupDto? practitioner = null) =>
        new(
            entity.Id,
            entity.ExamCaseId,
            entity.HeightCm,
            entity.WeightKg,
            VitalSign.CalculateBmi(entity.HeightCm, entity.WeightKg) ?? entity.Bmi,
            entity.PulseRate,
            entity.SystolicBp,
            entity.DiastolicBp,
            entity.RespiratoryRate,
            entity.TemperatureC,
            entity.PhysicalClassification,
            entity.ExtraMetricsJson,
            entity.RecordedBy,
            practitioner?.PractitionerCode,
            practitioner?.FullName,
            entity.RecordedAt,
            entity.UpdatedAt,
            entity.RowVersion);
}
