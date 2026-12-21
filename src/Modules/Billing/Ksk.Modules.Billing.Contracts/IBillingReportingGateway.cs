namespace Ksk.Modules.Billing.Contracts;

public sealed record BillingRevenueSummaryDto(
    decimal ConfirmedCashRevenue,
    decimal ConfirmedBankTransferRevenue,
    decimal ConfirmedTotalPaidRevenue,
    decimal ConfirmedCorporateDebtTotal,
    int ConfirmedPaidReceiptCount,
    int ConfirmedCorporateDebtCount);

/// <summary>
/// Cross-module read-only reporting gateway aggregating <c>billing.payment_records</c>
/// strictly inside the <c>billing</c> schema.
/// </summary>
public interface IBillingReportingGateway
{
    Task<BillingRevenueSummaryDto> GetRevenueSummaryAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        IReadOnlyCollection<Guid>? examCaseIds = null,
        CancellationToken cancellationToken = default);
}
