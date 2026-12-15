using FluentValidation;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.Iam.Application.Users.CreateUser;

internal sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Tên đăng nhập không được để trống.")
            .MaximumLength(64).WithMessage("Tên đăng nhập tối đa 64 ký tự.")
            .Matches("^[a-zA-Z0-9._-]+$").WithMessage("Tên đăng nhập chỉ được chứa chữ cái, chữ số và ký tự '.', '_', '-'.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu không được để trống.")
            .MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự.")
            .MaximumLength(128).WithMessage("Mật khẩu tối đa 128 ký tự.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ và tên không được để trống.")
            .MaximumLength(150).WithMessage("Họ và tên tối đa 150 ký tự.");

        RuleFor(x => x.Email)
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.")
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Định dạng email không hợp lệ.");

        RuleFor(x => x.Roles)
            .NotEmpty().WithMessage("Tài khoản phải được gán ít nhất một vai trò.")
            .Must(roles => roles is not null && roles.All(r => !string.IsNullOrWhiteSpace(r) && KskRoles.All.Contains(r.Trim())))
            .WithMessage("Danh sách vai trò chứa giá trị không hợp lệ.");
    }
}
