using FluentValidation;

namespace Ksk.Modules.Iam.Application.Specialties.CreateSpecialty;

internal sealed class CreateSpecialtyCommandValidator : AbstractValidator<CreateSpecialtyCommand>
{
    public CreateSpecialtyCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã chuyên khoa không được để trống.")
            .MaximumLength(32).WithMessage("Mã chuyên khoa tối đa 32 ký tự.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên chuyên khoa không được để trống.")
            .MaximumLength(120).WithMessage("Tên chuyên khoa tối đa 120 ký tự.");

        RuleFor(x => x.DefaultPrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Đơn giá khám mặc định không được âm.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThan((short)0).WithMessage("Thứ tự hiển thị phải lớn hơn 0.");

        RuleFor(x => x.IsLeaf)
            .Must((cmd, isLeaf) => !cmd.ParentSpecialtyId.HasValue || isLeaf)
            .WithMessage("Chuyên khoa con bắt buộc phải là chuyên khoa lá (isLeaf = true).");
    }
}
