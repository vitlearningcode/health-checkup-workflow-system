using FluentValidation;

namespace Ksk.Modules.Iam.Application.Auth.Login;

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Tên đăng nhập không được để trống.")
            .MaximumLength(64).WithMessage("Tên đăng nhập tối đa 64 ký tự.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu không được để trống.")
            .MaximumLength(255).WithMessage("Mật khẩu tối đa 255 ký tự.");
    }
}
