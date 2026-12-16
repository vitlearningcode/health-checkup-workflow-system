using FluentValidation;
using Ksk.Modules.Billing.Domain;

namespace Ksk.Modules.Billing.Application.Payments.ConfirmPayment;

internal sealed class ConfirmGatekeepingPaymentCommandValidator
    : AbstractValidator<ConfirmGatekeepingPaymentCommand>
{
    public ConfirmGatekeepingPaymentCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty().WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Phương thức thanh toán không được để trống.")
            .Must(m => PaymentMethods.GatekeepingIndividualMethods.Contains(m.Trim().ToUpperInvariant()))
            .WithMessage("Phương thức thu phí cổng vào chỉ chấp nhận CASH hoặc BANK_TRANSFER.");

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.Amount.HasValue)
            .WithMessage("Số tiền thu không được âm.");
    }
}
