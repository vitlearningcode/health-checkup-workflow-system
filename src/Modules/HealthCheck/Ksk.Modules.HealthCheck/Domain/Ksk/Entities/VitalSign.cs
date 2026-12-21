using System.Text.Json;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.vital_signs</c>.
/// Keeps <see cref="RecordedBy"/> strictly as a scalar <see cref="Guid"/> key (zero EF Core FK to <c>iam</c>).
/// PostgreSQL computes the stored column <c>bmi</c> rounded to 1 decimal place; domain helpers compute BMI rounded to 2 decimal places.
/// </summary>
public sealed class VitalSign
{
    public Guid Id { get; set; }

    public Guid ExamCaseId { get; set; }

    public decimal? HeightCm { get; set; }

    public decimal? WeightKg { get; set; }

    public decimal? Bmi { get; set; }

    public short? PulseRate { get; set; }

    public short? SystolicBp { get; set; }

    public short? DiastolicBp { get; set; }

    public short? RespiratoryRate { get; set; }

    public decimal? TemperatureC { get; set; }

    public short? PhysicalClassification { get; set; }

    public string? ExtraMetricsJson { get; set; }

    public Guid RecordedBy { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int RowVersion { get; set; } = 1;

    public ExamCase ExamCase { get; set; } = null!;

    public static decimal? CalculateBmi(decimal? heightCm, decimal? weightKg)
    {
        if (!heightCm.HasValue || !weightKg.HasValue || heightCm.Value <= 0m)
        {
            return null;
        }

        var heightM = heightCm.Value / 100m;
        return Math.Round(weightKg.Value / (heightM * heightM), 2, MidpointRounding.AwayFromZero);
    }

    public static Result ValidateMetrics(
        decimal? heightCm,
        decimal? weightKg,
        short? pulseRate,
        short? systolicBp,
        short? diastolicBp,
        short? respiratoryRate,
        decimal? temperatureC,
        short? physicalClassification,
        string? extraMetricsJson)
    {
        var hasAnyMetric =
            heightCm.HasValue ||
            weightKg.HasValue ||
            pulseRate.HasValue ||
            systolicBp.HasValue ||
            respiratoryRate.HasValue ||
            temperatureC.HasValue;

        if (!hasAnyMetric)
        {
            return Error.Validation(
                "VitalSigns.NoMetricProvided",
                "Phải nhập ít nhất một chỉ số thể lực hoặc sinh hiệu (chiều cao, cân nặng, mạch, huyết áp, nhịp thở hoặc nhiệt độ).");
        }

        if (heightCm.HasValue && (heightCm.Value < 25.0m || heightCm.Value > 250.0m))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidHeight",
                "Chiều cao phải nằm trong khoảng hợp lý từ 25.0 cm đến 250.0 cm.");
        }

        if (weightKg.HasValue && (weightKg.Value < 0.5m || weightKg.Value > 350.0m))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidWeight",
                "Cân nặng phải nằm trong khoảng hợp lý từ 0.5 kg đến 350.0 kg.");
        }

        if (pulseRate.HasValue && (pulseRate.Value < 30 || pulseRate.Value > 240))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidPulseRate",
                "Mạch phải nằm trong khoảng hợp lý từ 30 đến 240 lần/phút.");
        }

        if (systolicBp.HasValue != diastolicBp.HasValue)
        {
            return Error.Unprocessable(
                "VitalSigns.IncompleteBloodPressure",
                "Phải nhập đầy đủ cả huyết áp tâm thu và huyết áp tâm trương.");
        }

        if (systolicBp.HasValue && (systolicBp.Value < 40 || systolicBp.Value > 280))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidSystolicBp",
                "Huyết áp tâm thu phải nằm trong khoảng hợp lý từ 40 đến 280 mmHg.");
        }

        if (diastolicBp.HasValue && (diastolicBp.Value < 20 || diastolicBp.Value > 180))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidDiastolicBp",
                "Huyết áp tâm trương phải nằm trong khoảng hợp lý từ 20 đến 180 mmHg.");
        }

        if (systolicBp.HasValue && diastolicBp.HasValue && systolicBp.Value <= diastolicBp.Value)
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidBloodPressureLogic",
                "Huyết áp tâm thu phải lớn hơn huyết áp tâm trương.");
        }

        if (respiratoryRate.HasValue && (respiratoryRate.Value < 6 || respiratoryRate.Value > 120))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidRespiratoryRate",
                "Nhịp thở phải nằm trong khoảng hợp lý từ 6 đến 120 lần/phút.");
        }

        if (temperatureC.HasValue && (temperatureC.Value < 30.0m || temperatureC.Value > 45.0m))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidTemperature",
                "Nhiệt độ phải nằm trong khoảng hợp lý từ 30.0°C đến 45.0°C.");
        }

        if (physicalClassification.HasValue && (physicalClassification.Value < 1 || physicalClassification.Value > 5))
        {
            return Error.Unprocessable(
                "VitalSigns.InvalidClassification",
                "Phân loại thể lực phải từ Loại I (1) đến Loại V (5).");
        }

        if (!string.IsNullOrWhiteSpace(extraMetricsJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(extraMetricsJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return Error.Validation(
                        "VitalSigns.InvalidExtraMetricsJson",
                        "extraMetricsJson phải là một đối tượng JSON hợp lệ.");
                }
            }
            catch (JsonException)
            {
                return Error.Validation(
                    "VitalSigns.InvalidExtraMetricsJson",
                    "extraMetricsJson không đúng định dạng JSON.");
            }
        }

        return Result.Success();
    }

    public static Result<VitalSign> Create(
        Guid examCaseId,
        decimal? heightCm,
        decimal? weightKg,
        short? pulseRate,
        short? systolicBp,
        short? diastolicBp,
        short? respiratoryRate,
        decimal? temperatureC,
        short? physicalClassification,
        string? extraMetricsJson,
        Guid recordedByPractitionerId,
        DateTimeOffset utcNow)
    {
        var validation = ValidateMetrics(
            heightCm,
            weightKg,
            pulseRate,
            systolicBp,
            diastolicBp,
            respiratoryRate,
            temperatureC,
            physicalClassification,
            extraMetricsJson);

        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return new VitalSign
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCaseId,
            HeightCm = heightCm,
            WeightKg = weightKg,
            Bmi = CalculateBmi(heightCm, weightKg),
            PulseRate = pulseRate,
            SystolicBp = systolicBp,
            DiastolicBp = diastolicBp,
            RespiratoryRate = respiratoryRate,
            TemperatureC = temperatureC,
            PhysicalClassification = physicalClassification,
            ExtraMetricsJson = string.IsNullOrWhiteSpace(extraMetricsJson) ? null : extraMetricsJson.Trim(),
            RecordedBy = recordedByPractitionerId,
            RecordedAt = utcNow,
            UpdatedAt = utcNow,
            RowVersion = 1
        };
    }

    public Result Update(
        decimal? heightCm,
        decimal? weightKg,
        short? pulseRate,
        short? systolicBp,
        short? diastolicBp,
        short? respiratoryRate,
        decimal? temperatureC,
        short? physicalClassification,
        string? extraMetricsJson,
        Guid recordedByPractitionerId,
        int expectedRowVersion,
        DateTimeOffset utcNow)
    {
        if (RowVersion != expectedRowVersion)
        {
            return Error.Conflict(
                "VitalSigns.ConcurrencyConflict",
                "Dữ liệu sinh hiệu đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        var validation = ValidateMetrics(
            heightCm,
            weightKg,
            pulseRate,
            systolicBp,
            diastolicBp,
            respiratoryRate,
            temperatureC,
            physicalClassification,
            extraMetricsJson);

        if (validation.IsFailure)
        {
            return validation.Error;
        }

        HeightCm = heightCm;
        WeightKg = weightKg;
        Bmi = CalculateBmi(heightCm, weightKg);
        PulseRate = pulseRate;
        SystolicBp = systolicBp;
        DiastolicBp = diastolicBp;
        RespiratoryRate = respiratoryRate;
        TemperatureC = temperatureC;
        PhysicalClassification = physicalClassification;
        ExtraMetricsJson = string.IsNullOrWhiteSpace(extraMetricsJson) ? null : extraMetricsJson.Trim();
        RecordedBy = recordedByPractitionerId;
        UpdatedAt = utcNow;
        RowVersion++;

        return Result.Success();
    }
}
