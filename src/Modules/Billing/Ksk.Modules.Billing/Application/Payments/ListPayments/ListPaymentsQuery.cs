using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Billing.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Billing.Application.Payments.ListPayments;

public sealed record ListPaymentsQuery(
    Guid? ExamCaseId,
    string? PaymentMethod,
    string? Search) : IRequest<Result<IReadOnlyList<BillingPaymentDto>>>;

internal sealed class ListPaymentsQueryHandler(IPaymentRecordRepository paymentRecordRepository)
    : IRequestHandler<ListPaymentsQuery, Result<IReadOnlyList<BillingPaymentDto>>>
{
    public async Task<Result<IReadOnlyList<BillingPaymentDto>>> Handle(
        ListPaymentsQuery request,
        CancellationToken cancellationToken)
    {
        var records = await paymentRecordRepository.ListAsync(
            request.ExamCaseId,
            request.PaymentMethod,
            request.Search,
            cancellationToken);

        IReadOnlyList<BillingPaymentDto> dtos = records
            .Select(p => new BillingPaymentDto(
                p.Id,
                p.ExamCaseId,
                p.ReceiptCode,
                p.PaymentMethod,
                p.Amount,
                p.Status,
                p.ConfirmedBy,
                p.ConfirmedAt))
            .ToList();

        return Result.Success(dtos);
    }
}
