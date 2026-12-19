namespace Ksk.Modules.Billing.Contracts;

/// <summary>
/// Cross-module projection of <c>billing.payment_records</c>.
/// </summary>
public sealed record BillingPaymentDto(
    Guid Id,
    Guid ExamCaseId,
    string ReceiptCode,
    string PaymentMethod,
    decimal Amount,
    string Status,
    Guid ConfirmedBy,
    DateTimeOffset ConfirmedAt);
