using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Catalog;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.CreateTemplate;

internal sealed class CreateTemplateCommandValidator : AbstractValidator<CreateTemplateCommand>
{
    public CreateTemplateCommandValidator()
    {
        RuleFor(x => x.FormCode)
            .NotEmpty().WithMessage("Mã biểu mẫu (formCode) không được để trống.")
            .MaximumLength(50).WithMessage("Mã biểu mẫu tối đa 50 ký tự.");

        RuleFor(x => x.VersionNo)
            .Must(v => !v.HasValue || v.Value > 0)
            .WithMessage("Số phiên bản biểu mẫu phải lớn hơn 0.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Tiêu đề biểu mẫu không được để trống.")
            .MaximumLength(200).WithMessage("Tiêu đề biểu mẫu tối đa 200 ký tự.");

        RuleFor(x => x.LegalBasis)
            .NotEmpty().WithMessage("Căn cứ pháp lý không được để trống.")
            .MaximumLength(150).WithMessage("Căn cứ pháp lý tối đa 150 ký tự.");

        RuleFor(x => x.MinAgeYears)
            .GreaterThanOrEqualTo((short)0).WithMessage("Độ tuổi tối thiểu không được âm.");

        RuleFor(x => x.MaxAgeYears)
            .Must((cmd, maxAge) => !maxAge.HasValue || maxAge.Value >= cmd.MinAgeYears)
            .WithMessage("Độ tuổi tối đa phải lớn hơn hoặc bằng độ tuổi tối thiểu.");

        RuleFor(x => x.ConclusionMode)
            .NotEmpty().WithMessage("Chế độ kết luận không được để trống.")
            .Must(mode => !string.IsNullOrWhiteSpace(mode) && ConclusionModes.All.Contains(mode.Trim().ToUpperInvariant()))
            .WithMessage("Chế độ kết luận không hợp lệ.");

        RuleFor(x => x.EffectiveFrom)
            .NotEqual(default(DateOnly)).WithMessage("Ngày bắt đầu hiệu lực không hợp lệ.");

        RuleFor(x => x.EffectiveTo)
            .Must((cmd, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value >= cmd.EffectiveFrom)
            .WithMessage("Ngày kết thúc hiệu lực phải lớn hơn hoặc bằng ngày bắt đầu hiệu lực.");
    }
}
