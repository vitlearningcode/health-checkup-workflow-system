using Ksk.Modules.Billing.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Billing.Application.Payments.ConfirmPayment;

public sealed record ConfirmGatekeepingPaymentCommand(
    Guid ExamCaseId,
    string PaymentMethod,
    decimal? Amount = null) : IRequest<Result<BillingPaymentDto>>;
