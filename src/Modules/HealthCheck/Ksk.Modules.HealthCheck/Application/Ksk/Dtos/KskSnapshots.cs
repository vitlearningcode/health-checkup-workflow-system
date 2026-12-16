using System.Text.Json;
using System.Text.Json.Serialization;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Dtos;

public static class KskJsonOptions
{
    public static readonly JsonSerializerOptions CamelCase = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };
}

public sealed record PatientSnapshotDto(
    string CitizenIdType,
    string NationalityCode,
    string CitizenId,
    DateOnly? CitizenIdIssuedDate,
    string? CitizenIdIssuedPlace,
    string FullName,
    DateOnly DateOfBirth,
    string Gender,
    string? Ethnicity,
    string? BloodType,
    string? PhoneNumber,
    string? CurrentProvince,
    string? CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation,
    string? WorkplaceName)
{
    public static PatientSnapshotDto FromPatient(Patient patient) =>
        new(
            patient.CitizenIdType,
            patient.NationalityCode,
            patient.CitizenId,
            patient.CitizenIdIssuedDate,
            patient.CitizenIdIssuedPlace,
            patient.FullName,
            patient.DateOfBirth,
            patient.Gender,
            patient.Ethnicity,
            patient.BloodType,
            patient.PhoneNumber,
            patient.CurrentProvince,
            patient.CurrentWard,
            patient.CurrentStreetAddress,
            patient.Occupation,
            patient.WorkplaceName);
}

public sealed record GuardianSnapshotDto(
    string FullName,
    string Relationship,
    string? CitizenId,
    string? PhoneNumber);

public sealed record FamilyHistoryDto(
    bool HasDisease,
    string? Details);

public sealed record CurrentTreatmentDto(
    bool IsUnderTreatment,
    string? Details);

public sealed record PersonalMedicalChecklistDto(
    [property: JsonPropertyName("q01_illness_or_injury_5y")] bool Q01IllnessOrInjury5Y,
    [property: JsonPropertyName("q02_neuro_or_head_injury")] bool Q02NeuroOrHeadInjury,
    [property: JsonPropertyName("q03_eye_disease_or_low_vision")] bool Q03EyeDiseaseOrLowVision,
    [property: JsonPropertyName("q04_ear_hearing_balance")] bool Q04EarHearingBalance,
    [property: JsonPropertyName("q05_heart_disease_mi")] bool Q05HeartDiseaseMi,
    [property: JsonPropertyName("q06_cardiac_surgery_intervention")] bool Q06CardiacSurgeryIntervention,
    [property: JsonPropertyName("q07_hypertension")] bool Q07Hypertension,
    [property: JsonPropertyName("q08_dyspnea")] bool Q08Dyspnea,
    [property: JsonPropertyName("q09_lung_asthma_copd_bronchitis")] bool Q09LungAsthmaCopdBronchitis,
    [property: JsonPropertyName("q10_kidney_dialysis")] bool Q10KidneyDialysis,
    [property: JsonPropertyName("q11_alcohol_addiction")] bool Q11AlcoholAddiction,
    [property: JsonPropertyName("q12_diabetes_hyperglycemia")] bool Q12DiabetesHyperglycemia,
    [property: JsonPropertyName("q13_psychiatric_disorder")] bool Q13PsychiatricDisorder,
    [property: JsonPropertyName("q14_consciousness_disorder")] bool Q14ConsciousnessDisorder,
    [property: JsonPropertyName("q15_syncope_dizziness")] bool Q15SyncopeDizziness,
    [property: JsonPropertyName("q16_digestive_disease")] bool Q16DigestiveDisease,
    [property: JsonPropertyName("q17_sleep_disorder_apnea")] bool Q17SleepDisorderApnea,
    [property: JsonPropertyName("q18_stroke_paralysis")] bool Q18StrokeParalysis,
    [property: JsonPropertyName("q19_spine_disease_injury")] bool Q19SpineDiseaseInjury,
    [property: JsonPropertyName("q20_frequent_alcohol_use")] bool Q20FrequentAlcoholUse,
    [property: JsonPropertyName("q21_drug_substance_use")] bool Q21DrugSubstanceUse,
    [property: JsonPropertyName("q22_other_disease")] bool Q22OtherDisease)
{
    public static PersonalMedicalChecklistDto CreateEmpty() =>
        new(false, false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false, false);
}

public sealed record MedicalHistoryPayloadDto(
    string SchemaVersion,
    FamilyHistoryDto FamilyHistory,
    PersonalMedicalChecklistDto PersonalChecklist,
    string? OtherDiseaseDetails,
    CurrentTreatmentDto CurrentTreatment,
    string? ObstetricHistory)
{
    public const string DefaultSchemaVersion = "TT25_PL24_MAU03_HIST_V1";

    public static MedicalHistoryPayloadDto CreateDefault() =>
        new(
            DefaultSchemaVersion,
            new FamilyHistoryDto(false, null),
            PersonalMedicalChecklistDto.CreateEmpty(),
            null,
            new CurrentTreatmentDto(false, null),
            null);

    public MedicalHistoryPayloadDto Normalize() =>
        new(
            string.IsNullOrWhiteSpace(SchemaVersion) ? DefaultSchemaVersion : SchemaVersion.Trim(),
            FamilyHistory ?? new FamilyHistoryDto(false, null),
            PersonalChecklist ?? PersonalMedicalChecklistDto.CreateEmpty(),
            string.IsNullOrWhiteSpace(OtherDiseaseDetails) ? null : OtherDiseaseDetails.Trim(),
            CurrentTreatment ?? new CurrentTreatmentDto(false, null),
            string.IsNullOrWhiteSpace(ObstetricHistory) ? null : ObstetricHistory.Trim());
}
