using FluentValidation;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Vitals.UpsertVitalSigns;

internal sealed class UpsertVitalSignsCommandValidator : AbstractValidator<UpsertVitalSignsCommand>
{
    public UpsertVitalSignsCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.HeightCm)
            .InclusiveBetween(25.0m, 250.0m)
            .When(x => x.HeightCm.HasValue)
            .WithMessage("Chiều cao phải nằm trong khoảng từ 25.0 đến 250.0 cm.");

        RuleFor(x => x.WeightKg)
            .InclusiveBetween(0.5m, 350.0m)
            .When(x => x.WeightKg.HasValue)
            .WithMessage("Cân nặng phải nằm trong khoảng từ 0.5 đến 350.0 kg.");

        RuleFor(x => x.PulseRate)
            .InclusiveBetween((short)30, (short)240)
            .When(x => x.PulseRate.HasValue)
            .WithMessage("Mạch phải nằm trong khoảng từ 30 đến 240 lần/phút.");

        RuleFor(x => x.SystolicBp)
            .InclusiveBetween((short)40, (short)280)
            .When(x => x.SystolicBp.HasValue)
            .WithMessage("Huyết áp tâm thu phải nằm trong khoảng từ 40 đến 280 mmHg.");

        RuleFor(x => x.DiastolicBp)
            .InclusiveBetween((short)20, (short)180)
            .When(x => x.DiastolicBp.HasValue)
            .WithMessage("Huyết áp tâm trương phải nằm trong khoảng từ 20 đến 180 mmHg.");

        RuleFor(x => x)
            .Must(x => x.SystolicBp.HasValue == x.DiastolicBp.HasValue)
            .WithName("BloodPressure")
            .WithMessage("Phải nhập đầy đủ cả huyết áp tâm thu và huyết áp tâm trương.");

        RuleFor(x => x)
            .Must(x => !x.SystolicBp.HasValue || !x.DiastolicBp.HasValue || x.SystolicBp.Value > x.DiastolicBp.Value)
            .WithName("BloodPressure")
            .WithMessage("Huyết áp tâm thu phải lớn hơn huyết áp tâm trương.");

        RuleFor(x => x.RespiratoryRate)
            .InclusiveBetween((short)6, (short)120)
            .When(x => x.RespiratoryRate.HasValue)
            .WithMessage("Nhịp thở phải nằm trong khoảng từ 6 đến 120 lần/phút.");

        RuleFor(x => x.TemperatureC)
            .InclusiveBetween(30.0m, 45.0m)
            .When(x => x.TemperatureC.HasValue)
            .WithMessage("Nhiệt độ phải nằm trong khoảng từ 30.0°C đến 45.0°C.");

        RuleFor(x => x.PhysicalClassification)
            .InclusiveBetween((short)1, (short)5)
            .When(x => x.PhysicalClassification.HasValue)
            .WithMessage("Phân loại thể lực phải từ Loại I (1) đến Loại V (5).");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .When(x => x.RowVersion.HasValue)
            .WithMessage("rowVersion phải lớn hơn 0.");

        RuleFor(x => x)
            .Must(x =>
                x.HeightCm.HasValue ||
                x.WeightKg.HasValue ||
                x.PulseRate.HasValue ||
                x.SystolicBp.HasValue ||
                x.RespiratoryRate.HasValue ||
                x.TemperatureC.HasValue)
            .WithName("Metrics")
            .WithMessage("Phải nhập ít nhất một chỉ số thể lực hoặc sinh hiệu.");
    }
}
