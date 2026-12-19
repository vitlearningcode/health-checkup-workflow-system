using Ksk.Modules.Billing.Domain.Entities;

namespace Ksk.Modules.Billing.Domain.Repositories;

public interface IPaymentRecordRepository
{
    Task<IReadOnlyList<PaymentRecord>> ListAsync(
        Guid? examCaseId,
        string? paymentMethod,
        string? search,
        CancellationToken cancellationToken = default);

    Task<PaymentRecord?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PaymentRecord?> GetConfirmedByExamCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<bool> HasConfirmedPaymentAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<string> GenerateNextReceiptCodeAsync(
        string prefix,
        int year,
        CancellationToken cancellationToken = default);

    void Add(PaymentRecord record);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
