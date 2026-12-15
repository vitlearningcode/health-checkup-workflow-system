using FluentValidation;

namespace Ksk.Modules.Iam.Application.Specialties.UpdateSpecialtyPrice;

internal sealed class UpdateSpecialtyPriceCommandValidator : AbstractValidator<UpdateSpecialtyPriceCommand>
{
    public UpdateSpecialtyPriceCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã định danh chuyên khoa không hợp lệ.");

        RuleFor(x => x.DefaultPrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Đơn giá khám mặc định không được âm.");
    }
}
