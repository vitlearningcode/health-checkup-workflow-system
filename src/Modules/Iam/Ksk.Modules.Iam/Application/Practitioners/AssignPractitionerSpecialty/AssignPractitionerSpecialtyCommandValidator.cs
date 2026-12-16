using FluentValidation;

namespace Ksk.Modules.Iam.Application.Practitioners.AssignPractitionerSpecialty;

internal sealed class AssignPractitionerSpecialtyCommandValidator : AbstractValidator<AssignPractitionerSpecialtyCommand>
{
    public AssignPractitionerSpecialtyCommandValidator()
    {
        RuleFor(x => x.PractitionerId)
            .NotEmpty().WithMessage("Mã nhân sự y tế không hợp lệ.");

        RuleFor(x => x.SpecialtyId)
            .NotEmpty().WithMessage("Chuyên khoa phân công không được để trống.");

        RuleFor(x => x.AssignmentDecisionNo)
            .NotEmpty().WithMessage("Số quyết định phân công không được để trống.")
            .MaximumLength(80).WithMessage("Số quyết định phân công tối đa 80 ký tự.");

        RuleFor(x => x.EffectiveFrom)
            .NotEqual(default(DateOnly)).WithMessage("Ngày bắt đầu hiệu lực không hợp lệ.");

        RuleFor(x => x.EffectiveTo)
            .Must((cmd, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value >= cmd.EffectiveFrom)
            .WithMessage("Ngày kết thúc phân công chuyên khoa phải lớn hơn hoặc bằng ngày hiệu lực.");
    }
}
