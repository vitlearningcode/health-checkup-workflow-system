namespace Ksk.Modules.Billing.Domain.Entities;

/// <summary>
/// Maps to <c>billing.payment_records</c> (0 Cross-Schema FK).
/// Keeps <see cref="ExamCaseId"/> and <see cref="ConfirmedBy"/> strictly as scalar <see cref="Guid"/> keys.
/// </summary>
public sealed class PaymentRecord
{
    public Guid Id { get; set; }

    public Guid ExamCaseId { get; set; }

    public string ReceiptCode { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Status { get; set; } = Domain.PaymentStatuses.Confirmed;

    public Guid ConfirmedBy { get; set; }

    public DateTimeOffset ConfirmedAt { get; set; }
}
