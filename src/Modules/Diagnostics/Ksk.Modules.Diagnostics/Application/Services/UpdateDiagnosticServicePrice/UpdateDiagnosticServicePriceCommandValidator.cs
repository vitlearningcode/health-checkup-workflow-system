using FluentValidation;

namespace Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticServicePrice;

internal sealed class UpdateDiagnosticServicePriceCommandValidator
    : AbstractValidator<UpdateDiagnosticServicePriceCommand>
{
    public UpdateDiagnosticServicePriceCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã định danh dịch vụ cận lâm sàng không hợp lệ.");

        RuleFor(x => x.DefaultPrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Đơn giá mặc định không được âm.");
    }
}
