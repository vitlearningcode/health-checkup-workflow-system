using FluentValidation;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.CancelExamCase;

internal sealed class CancelExamCaseCommandValidator : AbstractValidator<CancelExamCaseCommand>
{
    public CancelExamCaseCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.CancelReason)
            .NotEmpty().WithMessage("Lý do hủy hồ sơ không được để trống.")
            .Must(r => r.Trim().Length >= 5)
            .WithMessage("Lý do hủy hồ sơ phải có tối thiểu 5 ký tự.");
    }
}
