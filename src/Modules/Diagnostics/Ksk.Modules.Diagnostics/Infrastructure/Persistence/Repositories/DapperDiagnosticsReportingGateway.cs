using Dapper;
using Ksk.Modules.Diagnostics.Contracts;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;

internal sealed class DapperDiagnosticsReportingGateway(
    IConfiguration configuration) : IDiagnosticsReportingGateway
{
    public async Task<DiagnosticsReportingSummaryDto> GetReportingSummaryAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        IReadOnlyCollection<Guid>? examCaseIds = null,
        CancellationToken cancellationToken = default)
    {
        if (examCaseIds is { Count: 0 })
        {
            return new DiagnosticsReportingSummaryDto(0m, 0, 0, 0, []);
        }

        var connectionString = configuration.GetConnectionString("HealthCheckDb")
            ?? throw new InvalidOperationException("Connection string 'HealthCheckDb' is not configured.");

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        var hasCaseFilter = examCaseIds is { Count: > 0 };
        var caseIdsArray = hasCaseFilter ? examCaseIds!.Distinct().ToArray() : [];

        var valueSql = hasCaseFilter
            ? """
              SELECT COALESCE(SUM(d.price_snapshot), 0)
              FROM diagnostics.diagnostic_orders d
              WHERE d.status <> 'CANCELLED'
                AND d.order_source <> 'PACKAGE_MANDATORY'
                AND d.ordered_at >= @FromUtc
                AND d.ordered_at < @ToUtc
                AND d.exam_case_id = ANY(@CaseIds);
              """
            : """
              SELECT COALESCE(SUM(d.price_snapshot), 0)
              FROM diagnostics.diagnostic_orders d
              WHERE d.status <> 'CANCELLED'
                AND d.order_source <> 'PACKAGE_MANDATORY'
                AND d.ordered_at >= @FromUtc
                AND d.ordered_at < @ToUtc;
              """;

        var categorySql = hasCaseFilter
            ? """
              SELECT
                  ds.category AS Category,
                  COUNT(*) FILTER (WHERE d.status = 'ORDERED')::int AS PendingCount,
                  COUNT(*) FILTER (WHERE d.status = 'RESULTED')::int AS ResultedCount,
                  COUNT(*) FILTER (WHERE d.status = 'RESULTED' AND d.abnormal_flag <> 'NORMAL')::int AS AbnormalCount
              FROM diagnostics.diagnostic_orders d
              INNER JOIN diagnostics.diagnostic_services ds ON ds.id = d.diagnostic_service_id
              WHERE d.status <> 'CANCELLED'
                AND d.ordered_at >= @FromUtc
                AND d.ordered_at < @ToUtc
                AND d.exam_case_id = ANY(@CaseIds)
              GROUP BY ds.category
              ORDER BY PendingCount DESC, ds.category ASC;
              """
            : """
              SELECT
                  ds.category AS Category,
                  COUNT(*) FILTER (WHERE d.status = 'ORDERED')::int AS PendingCount,
                  COUNT(*) FILTER (WHERE d.status = 'RESULTED')::int AS ResultedCount,
                  COUNT(*) FILTER (WHERE d.status = 'RESULTED' AND d.abnormal_flag <> 'NORMAL')::int AS AbnormalCount
              FROM diagnostics.diagnostic_orders d
              INNER JOIN diagnostics.diagnostic_services ds ON ds.id = d.diagnostic_service_id
              WHERE d.status <> 'CANCELLED'
                AND d.ordered_at >= @FromUtc
                AND d.ordered_at < @ToUtc
              GROUP BY ds.category
              ORDER BY PendingCount DESC, ds.category ASC;
              """;

        var parameters = new { FromUtc = fromUtc, ToUtc = toUtc, CaseIds = caseIdsArray };
        var supplementalValue = await conn.ExecuteScalarAsync<decimal>(
            new CommandDefinition(valueSql, parameters, cancellationToken: cancellationToken));

        var categoryRows = (await conn.QueryAsync<CategoryRow>(
            new CommandDefinition(categorySql, parameters, cancellationToken: cancellationToken)))
            .ToList();

        var metrics = categoryRows
            .Select(r => new DiagnosticCategoryQueueMetricDto(
                r.Category,
                r.PendingCount,
                r.ResultedCount,
                r.AbnormalCount))
            .ToList();

        return new DiagnosticsReportingSummaryDto(
            supplementalValue,
            metrics.Sum(m => m.PendingCount),
            metrics.Sum(m => m.ResultedCount),
            metrics.Sum(m => m.AbnormalCount),
            metrics);
    }

    private sealed class CategoryRow
    {
        public string Category { get; init; } = string.Empty;
        public int PendingCount { get; init; }
        public int ResultedCount { get; init; }
        public int AbnormalCount { get; init; }
    }
}
