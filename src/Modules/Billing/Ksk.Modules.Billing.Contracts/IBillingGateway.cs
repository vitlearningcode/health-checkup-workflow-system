using Ksk.SharedKernel.Results;

namespace Ksk.Modules.Billing.Contracts;

/// <summary>
/// Cross-module gateway allowing <c>HealthCheck</c> to inspect confirmed receipts
/// and record <c>CORPORATE_DEBT</c> confirmations during corporate exam-day check-in.
/// </summary>
public interface IBillingGateway
{
    Task<BillingPaymentDto?> GetConfirmedPaymentByCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BillingPaymentDto>> ListPaymentsByCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<Result<BillingPaymentDto>> RecordCorporateDebtConfirmationAsync(
        Guid examCaseId,
        decimal amount,
        Guid confirmedByUserId,
        CancellationToken cancellationToken = default);
}
