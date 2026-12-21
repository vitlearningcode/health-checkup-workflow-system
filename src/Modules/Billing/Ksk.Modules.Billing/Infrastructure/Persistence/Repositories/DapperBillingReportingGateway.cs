using Dapper;
using Ksk.Modules.Billing.Contracts;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Ksk.Modules.Billing.Infrastructure.Persistence.Repositories;

internal sealed class DapperBillingReportingGateway(
    IConfiguration configuration) : IBillingReportingGateway
{
    public async Task<BillingRevenueSummaryDto> GetRevenueSummaryAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        IReadOnlyCollection<Guid>? examCaseIds = null,
        CancellationToken cancellationToken = default)
    {
        if (examCaseIds is { Count: 0 })
        {
            return new BillingRevenueSummaryDto(0m, 0m, 0m, 0m, 0, 0);
        }

        var connectionString = configuration.GetConnectionString("HealthCheckDb")
            ?? throw new InvalidOperationException("Connection string 'HealthCheckDb' is not configured.");

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        var hasCaseFilter = examCaseIds is { Count: > 0 };
        var caseIdsArray = hasCaseFilter ? examCaseIds!.Distinct().ToArray() : [];

        var sql = hasCaseFilter
            ? """
              SELECT
                  COALESCE(SUM(CASE WHEN payment_method = 'CASH' THEN amount ELSE 0 END), 0) AS ConfirmedCashRevenue,
                  COALESCE(SUM(CASE WHEN payment_method = 'BANK_TRANSFER' THEN amount ELSE 0 END), 0) AS ConfirmedBankTransferRevenue,
                  COALESCE(SUM(CASE WHEN payment_method IN ('CASH', 'BANK_TRANSFER') THEN amount ELSE 0 END), 0) AS ConfirmedTotalPaidRevenue,
                  COALESCE(SUM(CASE WHEN payment_method = 'CORPORATE_DEBT' THEN amount ELSE 0 END), 0) AS ConfirmedCorporateDebtTotal,
                  COUNT(*) FILTER (WHERE payment_method IN ('CASH', 'BANK_TRANSFER'))::int AS ConfirmedPaidReceiptCount,
                  COUNT(*) FILTER (WHERE payment_method = 'CORPORATE_DEBT')::int AS ConfirmedCorporateDebtCount
              FROM billing.payment_records
              WHERE status = 'CONFIRMED'
                AND confirmed_at >= @FromUtc
                AND confirmed_at < @ToUtc
                AND exam_case_id = ANY(@CaseIds);
              """
            : """
              SELECT
                  COALESCE(SUM(CASE WHEN payment_method = 'CASH' THEN amount ELSE 0 END), 0) AS ConfirmedCashRevenue,
                  COALESCE(SUM(CASE WHEN payment_method = 'BANK_TRANSFER' THEN amount ELSE 0 END), 0) AS ConfirmedBankTransferRevenue,
                  COALESCE(SUM(CASE WHEN payment_method IN ('CASH', 'BANK_TRANSFER') THEN amount ELSE 0 END), 0) AS ConfirmedTotalPaidRevenue,
                  COALESCE(SUM(CASE WHEN payment_method = 'CORPORATE_DEBT' THEN amount ELSE 0 END), 0) AS ConfirmedCorporateDebtTotal,
                  COUNT(*) FILTER (WHERE payment_method IN ('CASH', 'BANK_TRANSFER'))::int AS ConfirmedPaidReceiptCount,
                  COUNT(*) FILTER (WHERE payment_method = 'CORPORATE_DEBT')::int AS ConfirmedCorporateDebtCount
              FROM billing.payment_records
              WHERE status = 'CONFIRMED'
                AND confirmed_at >= @FromUtc
                AND confirmed_at < @ToUtc;
              """;

        var row = await conn.QuerySingleAsync<BillingRevenueRow>(
            new CommandDefinition(
                sql,
                new { FromUtc = fromUtc, ToUtc = toUtc, CaseIds = caseIdsArray },
                cancellationToken: cancellationToken));

        return new BillingRevenueSummaryDto(
            row.ConfirmedCashRevenue,
            row.ConfirmedBankTransferRevenue,
            row.ConfirmedTotalPaidRevenue,
            row.ConfirmedCorporateDebtTotal,
            row.ConfirmedPaidReceiptCount,
            row.ConfirmedCorporateDebtCount);
    }

    private sealed class BillingRevenueRow
    {
        public decimal ConfirmedCashRevenue { get; init; }
        public decimal ConfirmedBankTransferRevenue { get; init; }
        public decimal ConfirmedTotalPaidRevenue { get; init; }
        public decimal ConfirmedCorporateDebtTotal { get; init; }
        public int ConfirmedPaidReceiptCount { get; init; }
        public int ConfirmedCorporateDebtCount { get; init; }
    }
}
