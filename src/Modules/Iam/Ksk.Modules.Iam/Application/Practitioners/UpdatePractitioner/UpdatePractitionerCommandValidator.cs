using FluentValidation;

namespace Ksk.Modules.Iam.Application.Practitioners.UpdatePractitioner;

internal sealed class UpdatePractitionerCommandValidator : AbstractValidator<UpdatePractitionerCommand>
{
    public UpdatePractitionerCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã định danh nhân sự không hợp lệ.");

        RuleFor(x => x.PractitionerCode)
            .NotEmpty().WithMessage("Mã nhân sự y tế không được để trống.")
            .MaximumLength(32).WithMessage("Mã nhân sự y tế tối đa 32 ký tự.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ và tên nhân sự không được để trống.")
            .MaximumLength(150).WithMessage("Họ và tên tối đa 150 ký tự.");

        RuleFor(x => x.ProfessionalTitle)
            .NotEmpty().WithMessage("Chức danh chuyên môn không được để trống.")
            .MaximumLength(80).WithMessage("Chức danh chuyên môn tối đa 80 ký tự.");

        RuleFor(x => x.LicenseNumber)
            .NotEmpty().WithMessage("Số giấy phép hành nghề không được để trống.")
            .MaximumLength(64).WithMessage("Số giấy phép hành nghề tối đa 64 ký tự.");

        RuleFor(x => x.LicenseIssuedDate)
            .NotEqual(default(DateOnly)).WithMessage("Ngày cấp giấy phép hành nghề không hợp lệ.");

        RuleFor(x => x.LicenseExpiryDate)
            .Must((cmd, expiry) => !expiry.HasValue || expiry.Value > cmd.LicenseIssuedDate)
            .WithMessage("Ngày hết hạn giấy phép hành nghề phải sau ngày cấp.");
    }
}
