using System.Globalization;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;

public interface IHealthClassificationStrategy
{
    string StrategyName { get; }

    bool CanHandle(HealthClassificationContext context);

    HealthClassificationEvaluationDto Evaluate(HealthClassificationContext context);
}

public interface IHealthClassificationRuleEngine
{
    HealthClassificationEvaluationDto Evaluate(HealthClassificationContext context);

    string SerializeSnapshot(HealthClassificationEvaluationDto evaluation);
}

internal static class AbnormalHighlightCollector
{
    public static IReadOnlyList<AbnormalHighlightDto> Collect(HealthClassificationContext context)
    {
        var highlights = new List<AbnormalHighlightDto>();

        CollectVitalSignHighlights(context.ExamCase.VitalSign, highlights);
        CollectClinicalObservationHighlights(context, highlights);
        CollectDiagnosticHighlights(context.DiagnosticOrders, highlights);

        return highlights;
    }

    private static void CollectVitalSignHighlights(VitalSign? vitals, List<AbnormalHighlightDto> highlights)
    {
        if (vitals is null)
        {
            return;
        }

        const string sourceType = "VITAL_SIGNS";
        const string sourceName = "Thể lực & Sinh hiệu";

        var bmi = vitals.Bmi ?? VitalSign.CalculateBmi(vitals.HeightCm, vitals.WeightKg);
        if (bmi.HasValue)
        {
            if (bmi.Value < 18.5m)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "BMI",
                    "Chỉ số khối cơ thể (BMI)",
                    $"{bmi.Value.ToString("0.0#", CultureInfo.InvariantCulture)} kg/m²",
                    ClinicalAbnormalFlags.Low,
                    sourceName));
            }
            else if (bmi.Value >= 25.0m)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "BMI",
                    "Chỉ số khối cơ thể (BMI)",
                    $"{bmi.Value.ToString("0.0#", CultureInfo.InvariantCulture)} kg/m²",
                    ClinicalAbnormalFlags.High,
                    sourceName));
            }
        }

        if (vitals.SystolicBp.HasValue && vitals.DiastolicBp.HasValue)
        {
            var bpDisplay = $"{vitals.SystolicBp.Value}/{vitals.DiastolicBp.Value} mmHg";
            if (vitals.SystolicBp.Value >= 140 || vitals.DiastolicBp.Value >= 90)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "BP",
                    "Huyết áp",
                    bpDisplay,
                    ClinicalAbnormalFlags.High,
                    sourceName));
            }
            else if (vitals.SystolicBp.Value < 90 || vitals.DiastolicBp.Value < 60)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "BP",
                    "Huyết áp",
                    bpDisplay,
                    ClinicalAbnormalFlags.Low,
                    sourceName));
            }
        }

        if (vitals.PulseRate.HasValue)
        {
            if (vitals.PulseRate.Value > 100)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "PULSE",
                    "Mạch",
                    $"{vitals.PulseRate.Value} lần/phút",
                    ClinicalAbnormalFlags.High,
                    sourceName));
            }
            else if (vitals.PulseRate.Value < 60)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "PULSE",
                    "Mạch",
                    $"{vitals.PulseRate.Value} lần/phút",
                    ClinicalAbnormalFlags.Low,
                    sourceName));
            }
        }

        if (vitals.TemperatureC.HasValue)
        {
            if (vitals.TemperatureC.Value >= 37.5m)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "TEMP",
                    "Nhiệt độ",
                    $"{vitals.TemperatureC.Value.ToString("0.0", CultureInfo.InvariantCulture)} °C",
                    ClinicalAbnormalFlags.High,
                    sourceName));
            }
            else if (vitals.TemperatureC.Value < 35.5m)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "TEMP",
                    "Nhiệt độ",
                    $"{vitals.TemperatureC.Value.ToString("0.0", CultureInfo.InvariantCulture)} °C",
                    ClinicalAbnormalFlags.Low,
                    sourceName));
            }
        }

        if (vitals.RespiratoryRate.HasValue)
        {
            if (vitals.RespiratoryRate.Value > 20)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "RESP",
                    "Nhịp thở",
                    $"{vitals.RespiratoryRate.Value} lần/phút",
                    ClinicalAbnormalFlags.High,
                    sourceName));
            }
            else if (vitals.RespiratoryRate.Value < 12)
            {
                highlights.Add(new AbnormalHighlightDto(
                    sourceType,
                    "RESP",
                    "Nhịp thở",
                    $"{vitals.RespiratoryRate.Value} lần/phút",
                    ClinicalAbnormalFlags.Low,
                    sourceName));
            }
        }
    }

    private static void CollectClinicalObservationHighlights(
        HealthClassificationContext context,
        List<AbnormalHighlightDto> highlights)
    {
        foreach (var station in context.ExamCase.Stations
                     .Where(s => s.Status != StationStatuses.Exempted)
                     .OrderBy(s => s.OrderedAt))
        {
            context.Specialties.TryGetValue(station.SpecialtyId, out var spec);
            var stationName = spec?.Name ?? station.SpecialtyId.ToString();

            foreach (var obs in station.Observations.Where(o => o.AbnormalFlag != ClinicalAbnormalFlags.Normal))
            {
                context.ParameterDefs.TryGetValue(obs.ParameterDefId, out var paramDef);
                var code = paramDef?.ParamCode ?? obs.ParameterDefId.ToString();
                var label = paramDef?.ParamName ?? code;
                var valueDisplay = FormatObservationValue(obs, paramDef?.Unit);

                highlights.Add(new AbnormalHighlightDto(
                    "CLINICAL_OBSERVATION",
                    code,
                    label,
                    valueDisplay,
                    obs.AbnormalFlag,
                    stationName));
            }
        }
    }

    private static void CollectDiagnosticHighlights(
        IReadOnlyList<DiagnosticOrderSummaryDto> diagnosticOrders,
        List<AbnormalHighlightDto> highlights)
    {
        foreach (var order in diagnosticOrders.Where(o =>
                     o.Status == "RESULTED" &&
                     o.AbnormalFlag != ClinicalAbnormalFlags.Normal))
        {
            var valueDisplay = order.ResultNumeric.HasValue
                ? string.IsNullOrWhiteSpace(order.UnitSnapshot)
                    ? order.ResultNumeric.Value.ToString("0.####", CultureInfo.InvariantCulture)
                    : $"{order.ResultNumeric.Value.ToString("0.####", CultureInfo.InvariantCulture)} {order.UnitSnapshot}"
                : !string.IsNullOrWhiteSpace(order.ResultText)
                    ? order.ResultText.Trim()
                    : "Bất thường";

            highlights.Add(new AbnormalHighlightDto(
                "DIAGNOSTIC_ORDER",
                order.ServiceCode,
                order.ServiceNameSnapshot,
                valueDisplay,
                order.AbnormalFlag,
                order.Category));
        }
    }

    private static string FormatObservationValue(ClinicalObservation obs, string? unit)
    {
        if (obs.ValueNumeric.HasValue)
        {
            var num = obs.ValueNumeric.Value.ToString("0.####", CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(unit) ? num : $"{num} {unit}";
        }

        if (!string.IsNullOrWhiteSpace(obs.ValueText))
        {
            return obs.ValueText.Trim();
        }

        if (!string.IsNullOrWhiteSpace(obs.ValueCode))
        {
            return obs.ValueCode.Trim();
        }

        if (obs.ValueBool.HasValue)
        {
            return obs.ValueBool.Value ? "Có / Dương tính" : "Không / Âm tính";
        }

        return obs.AbnormalFlag;
    }
}

public sealed class OnDemandSkipClassificationStrategy : IHealthClassificationStrategy
{
    public string StrategyName => nameof(OnDemandSkipClassificationStrategy);

    public bool CanHandle(HealthClassificationContext context) =>
        string.Equals(context.ExamCase.PurposeType, ExamPurposeTypes.OnDemand, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(context.ExamCase.TemplateVersion?.ConclusionMode, ConclusionModes.SpecialtyOnly, StringComparison.OrdinalIgnoreCase);

    public HealthClassificationEvaluationDto Evaluate(HealthClassificationContext context)
    {
        var highlights = AbnormalHighlightCollector.Collect(context);
        return new HealthClassificationEvaluationDto(
            StrategyName,
            IsClassificationApplicable: false,
            SuggestedClassification: null,
            SkipReason: "Hồ sơ khám sức khỏe theo yêu cầu (ON_DEMAND) chỉ kết luận theo các hạng mục đăng ký, không phân loại sức khỏe tổng quát Loại I–V.",
            PhysicalClassification: context.ExamCase.VitalSign?.PhysicalClassification,
            MaxSpecialtyClassification: null,
            DecidingSources: [],
            AbnormalHighlights: highlights);
    }
}

public sealed class RoutineWorstCaseClassificationStrategy : IHealthClassificationStrategy
{
    public string StrategyName => nameof(RoutineWorstCaseClassificationStrategy);

    public bool CanHandle(HealthClassificationContext context)
    {
        if (string.Equals(context.ExamCase.PurposeType, ExamPurposeTypes.OnDemand, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var mode = context.ExamCase.TemplateVersion?.ConclusionMode;
        return string.IsNullOrWhiteSpace(mode) ||
               string.Equals(mode, ConclusionModes.Classification1To5, StringComparison.OrdinalIgnoreCase);
    }

    public HealthClassificationEvaluationDto Evaluate(HealthClassificationContext context)
    {
        var candidates = new List<ClassificationSourceDto>();
        short? physicalClass = context.ExamCase.VitalSign?.PhysicalClassification;

        if (context.ExamCase.VitalSign is not null && physicalClass.HasValue)
        {
            candidates.Add(new ClassificationSourceDto(
                SourceType: "VITAL_SIGNS",
                SourceId: context.ExamCase.VitalSign.Id,
                SourceCode: "PHYSICAL",
                SourceName: "Thể lực & Sinh hiệu",
                Classification: physicalClass.Value,
                ConclusionSummary: BuildPhysicalSummary(context.ExamCase.VitalSign)));
        }

        short? maxSpecialtyClass = null;
        foreach (var station in context.ExamCase.Stations
                     .Where(s => s.Status == StationStatuses.Completed && s.SpecialtyClassification.HasValue)
                     .OrderBy(s => s.OrderedAt))
        {
            var cls = station.SpecialtyClassification!.Value;
            if (!maxSpecialtyClass.HasValue || cls > maxSpecialtyClass.Value)
            {
                maxSpecialtyClass = cls;
            }

            context.Specialties.TryGetValue(station.SpecialtyId, out var spec);
            candidates.Add(new ClassificationSourceDto(
                SourceType: "CLINICAL_STATION",
                SourceId: station.Id,
                SourceCode: spec?.Code ?? string.Empty,
                SourceName: spec?.Name ?? station.SpecialtyId.ToString(),
                Classification: cls,
                ConclusionSummary: station.SpecialtyConclusion));
        }

        short? suggested = candidates.Count > 0 ? candidates.Max(c => c.Classification) : null;
        var decidingSources = suggested.HasValue
            ? candidates
                .Where(c => c.Classification == suggested.Value)
                .OrderBy(c => c.SourceType, StringComparer.Ordinal)
                .ThenBy(c => c.SourceCode, StringComparer.Ordinal)
                .ToList()
            : [];

        var highlights = AbnormalHighlightCollector.Collect(context);

        return new HealthClassificationEvaluationDto(
            StrategyName,
            IsClassificationApplicable: true,
            SuggestedClassification: suggested,
            SkipReason: suggested.HasValue ? null : "Chưa có dữ liệu phân loại thể lực hoặc chuyên khoa đã hoàn tất.",
            PhysicalClassification: physicalClass,
            MaxSpecialtyClassification: maxSpecialtyClass,
            DecidingSources: decidingSources,
            AbnormalHighlights: highlights);
    }

    private static string? BuildPhysicalSummary(VitalSign vitalSign)
    {
        var parts = new List<string>();
        var bmi = vitalSign.Bmi ?? VitalSign.CalculateBmi(vitalSign.HeightCm, vitalSign.WeightKg);
        if (bmi.HasValue)
        {
            parts.Add($"BMI {bmi.Value.ToString("0.0#", CultureInfo.InvariantCulture)}");
        }

        if (vitalSign.SystolicBp.HasValue && vitalSign.DiastolicBp.HasValue)
        {
            parts.Add($"HA {vitalSign.SystolicBp.Value}/{vitalSign.DiastolicBp.Value} mmHg");
        }

        if (vitalSign.PulseRate.HasValue)
        {
            parts.Add($"Mạch {vitalSign.PulseRate.Value} l/p");
        }

        return parts.Count > 0 ? string.Join(", ", parts) : null;
    }
}
