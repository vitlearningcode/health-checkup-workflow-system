using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Billing.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Billing.Application.Payments.GetPaymentById;

public sealed record GetPaymentByIdQuery(Guid Id) : IRequest<Result<BillingPaymentDto>>;

internal sealed class GetPaymentByIdQueryHandler(IPaymentRecordRepository paymentRecordRepository)
    : IRequestHandler<GetPaymentByIdQuery, Result<BillingPaymentDto>>
{
    public async Task<Result<BillingPaymentDto>> Handle(
        GetPaymentByIdQuery request,
        CancellationToken cancellationToken)
    {
        var p = await paymentRecordRepository.GetByIdAsync(request.Id, cancellationToken);
        if (p is null)
        {
            return Error.NotFound(
                "Billing.PaymentNotFound",
                $"Không tìm thấy biên lai thanh toán '{request.Id}'.");
        }

        return new BillingPaymentDto(
            p.Id,
            p.ExamCaseId,
            p.ReceiptCode,
            p.PaymentMethod,
            p.Amount,
            p.Status,
            p.ConfirmedBy,
            p.ConfirmedAt);
    }
}
