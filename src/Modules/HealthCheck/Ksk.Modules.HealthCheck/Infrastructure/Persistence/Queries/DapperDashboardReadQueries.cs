using Dapper;
using Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Queries;

/// <summary>
/// Dapper read-model querying strictly <c>ksk.*</c> tables (zero cross-schema SQL to
/// <c>iam</c>, <c>billing</c>, or <c>diagnostics</c>).
/// </summary>
internal sealed class DapperDashboardReadQueries(
    IConfiguration configuration) : IDashboardReadQueries
{
    public async Task<HealthCheckDashboardRawData> GetHealthCheckMetricsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        Guid? contractId,
        CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("HealthCheckDb")
            ?? throw new InvalidOperationException("Connection string 'HealthCheckDb' is not configured.");

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        var parameters = new { FromUtc = fromUtc, ToUtc = toUtc, ContractId = contractId };

        const string caseIdsSql = """
            SELECT id
            FROM ksk.exam_cases
            WHERE registered_at >= @FromUtc
              AND registered_at < @ToUtc
              AND (@ContractId IS NULL OR corporate_contract_id = @ContractId);
            """;

        const string kpiSql = """
            SELECT
                COUNT(*)::int AS TotalCases,
                COUNT(*) FILTER (WHERE status = 'REGISTERED')::int AS RegisteredCount,
                COUNT(*) FILTER (WHERE status = 'IN_PROGRESS')::int AS InProgressCount,
                COUNT(*) FILTER (WHERE status = 'READY_FOR_CONCLUSION')::int AS ReadyForConclusionCount,
                COUNT(*) FILTER (WHERE status = 'CONCLUDED_LOCKED')::int AS ConcludedLockedCount,
                COUNT(*) FILTER (WHERE status = 'AMENDED')::int AS AmendedCount,
                COUNT(*) FILTER (WHERE status = 'CANCELLED')::int AS CancelledCount,
                COUNT(*) FILTER (WHERE exam_mode = 'INDIVIDUAL')::int AS IndividualCaseCount,
                COUNT(*) FILTER (WHERE exam_mode = 'CORPORATE_BATCH')::int AS CorporateCaseCount,
                COALESCE(SUM(package_price_snapshot) FILTER (WHERE billing_status IN ('PAID', 'CONTRACT_DEBT') AND status <> 'CANCELLED'), 0) AS PackageRevenueTotal
            FROM ksk.exam_cases
            WHERE registered_at >= @FromUtc
              AND registered_at < @ToUtc
              AND (@ContractId IS NULL OR corporate_contract_id = @ContractId);
            """;

        const string supplementalStationSql = """
            SELECT COALESCE(SUM(se.price_snapshot), 0)
            FROM ksk.station_executions se
            INNER JOIN ksk.exam_cases ec ON ec.id = se.exam_case_id
            WHERE se.order_source <> 'PACKAGE_MANDATORY'
              AND ec.status <> 'CANCELLED'
              AND ec.registered_at >= @FromUtc
              AND ec.registered_at < @ToUtc
              AND (@ContractId IS NULL OR ec.corporate_contract_id = @ContractId);
            """;

        const string classificationSql = """
            SELECT
                cv.final_classification AS FinalClassification,
                ec.purpose_type AS PurposeType,
                COUNT(*)::int AS Cnt
            FROM ksk.conclusion_versions cv
            INNER JOIN ksk.exam_cases ec ON ec.id = cv.exam_case_id
            WHERE cv.is_current = TRUE
              AND ec.status IN ('CONCLUDED_LOCKED', 'AMENDED')
              AND ec.registered_at >= @FromUtc
              AND ec.registered_at < @ToUtc
              AND (@ContractId IS NULL OR ec.corporate_contract_id = @ContractId)
            GROUP BY cv.final_classification, ec.purpose_type;
            """;

        const string dailySql = """
            WITH reg AS (
                SELECT (registered_at AT TIME ZONE 'Asia/Ho_Chi_Minh')::date AS dt, COUNT(*)::int AS cnt
                FROM ksk.exam_cases
                WHERE registered_at >= @FromUtc
                  AND registered_at < @ToUtc
                  AND (@ContractId IS NULL OR corporate_contract_id = @ContractId)
                GROUP BY dt
            ),
            concl AS (
                SELECT (concluded_at AT TIME ZONE 'Asia/Ho_Chi_Minh')::date AS dt, COUNT(*)::int AS cnt
                FROM ksk.exam_cases
                WHERE concluded_at IS NOT NULL
                  AND concluded_at >= @FromUtc
                  AND concluded_at < @ToUtc
                  AND (@ContractId IS NULL OR corporate_contract_id = @ContractId)
                GROUP BY dt
            )
            SELECT
                COALESCE(reg.dt, concl.dt) AS Date,
                COALESCE(reg.cnt, 0)::int AS RegisteredCount,
                COALESCE(concl.cnt, 0)::int AS ConcludedCount
            FROM reg
            FULL OUTER JOIN concl ON reg.dt = concl.dt
            ORDER BY Date ASC;
            """;

        const string stationQueueSql = """
            SELECT
                se.specialty_id AS SpecialtyId,
                COUNT(*) FILTER (WHERE se.status = 'PENDING')::int AS PendingCount,
                COUNT(*) FILTER (WHERE se.status = 'IN_PROGRESS')::int AS InProgressCount
            FROM ksk.station_executions se
            INNER JOIN ksk.exam_cases ec ON ec.id = se.exam_case_id
            WHERE se.status IN ('PENDING', 'IN_PROGRESS')
              AND ec.status IN ('IN_PROGRESS', 'READY_FOR_CONCLUSION', 'AMENDED')
              AND (@ContractId IS NULL OR ec.corporate_contract_id = @ContractId)
            GROUP BY se.specialty_id;
            """;

        const string corporateProgressSql = """
            SELECT
                cc.id AS ContractId,
                cc.contract_code AS ContractCode,
                cc.company_name AS CompanyName,
                cc.status AS Status,
                cc.expected_headcount AS ExpectedHeadcount,
                COUNT(ec.id) FILTER (WHERE ec.status <> 'CANCELLED')::int AS RegisteredCount,
                COUNT(ec.id) FILTER (WHERE ec.status IN ('IN_PROGRESS', 'READY_FOR_CONCLUSION', 'CONCLUDED_LOCKED', 'AMENDED'))::int AS CheckedInCount,
                COUNT(ec.id) FILTER (WHERE ec.status = 'CONCLUDED_LOCKED')::int AS ConcludedCount,
                COUNT(ec.id) FILTER (WHERE ec.status = 'CANCELLED')::int AS CancelledCount
            FROM ksk.corporate_contracts cc
            LEFT JOIN ksk.exam_cases ec ON ec.corporate_contract_id = cc.id
            WHERE cc.status IN ('ACTIVE', 'COMPLETED')
              AND (@ContractId IS NULL OR cc.id = @ContractId)
            GROUP BY cc.id, cc.contract_code, cc.company_name, cc.status, cc.expected_headcount
            ORDER BY cc.start_date DESC, cc.contract_code ASC;
            """;

        var caseIds = (await conn.QueryAsync<Guid>(
            new CommandDefinition(caseIdsSql, parameters, cancellationToken: cancellationToken))).ToList();

        var kpi = await conn.QuerySingleAsync<KpiRow>(
            new CommandDefinition(kpiSql, parameters, cancellationToken: cancellationToken));

        var supplementalStationValue = await conn.ExecuteScalarAsync<decimal>(
            new CommandDefinition(supplementalStationSql, parameters, cancellationToken: cancellationToken));

        var classRows = (await conn.QueryAsync<ClassificationRow>(
            new CommandDefinition(classificationSql, parameters, cancellationToken: cancellationToken))).ToList();

        var dailyRows = (await conn.QueryAsync<DailyRow>(
            new CommandDefinition(dailySql, parameters, cancellationToken: cancellationToken))).ToList();

        var queueRows = (await conn.QueryAsync<StationQueueRow>(
            new CommandDefinition(stationQueueSql, parameters, cancellationToken: cancellationToken))).ToList();

        var contractRows = (await conn.QueryAsync<ContractProgressRow>(
            new CommandDefinition(corporateProgressSql, parameters, cancellationToken: cancellationToken))).ToList();

        var classCounts = new Dictionary<short, int>();
        var onDemandCount = 0;
        foreach (var row in classRows)
        {
            if (row.PurposeType == "ON_DEMAND" || !row.FinalClassification.HasValue)
            {
                onDemandCount += row.Cnt;
            }
            else
            {
                classCounts[row.FinalClassification.Value] =
                    classCounts.GetValueOrDefault(row.FinalClassification.Value, 0) + row.Cnt;
            }
        }

        var dailyVolume = dailyRows
            .Select(d => new DailyVolumePointDto(
                DateOnly.FromDateTime(d.Date),
                d.RegisteredCount,
                d.ConcludedCount))
            .ToList();

        var stationQueues = queueRows
            .Select(q => (q.SpecialtyId, q.PendingCount, q.InProgressCount))
            .ToList();

        var corporateProgress = contractRows
            .Select(c =>
            {
                var denom = c.ExpectedHeadcount > 0 ? c.ExpectedHeadcount : c.RegisteredCount;
                var pct = denom > 0
                    ? Math.Round((decimal)c.ConcludedCount * 100m / denom, 1, MidpointRounding.AwayFromZero)
                    : 0m;
                return new CorporateContractProgressDto(
                    c.ContractId,
                    c.ContractCode,
                    c.CompanyName,
                    c.Status,
                    c.ExpectedHeadcount,
                    c.RegisteredCount,
                    c.CheckedInCount,
                    c.ConcludedCount,
                    c.CancelledCount,
                    pct);
            })
            .ToList();

        return new HealthCheckDashboardRawData(
            caseIds,
            kpi.TotalCases,
            kpi.RegisteredCount,
            kpi.InProgressCount,
            kpi.ReadyForConclusionCount,
            kpi.ConcludedLockedCount,
            kpi.AmendedCount,
            kpi.CancelledCount,
            kpi.IndividualCaseCount,
            kpi.CorporateCaseCount,
            kpi.PackageRevenueTotal,
            supplementalStationValue,
            classCounts,
            onDemandCount,
            dailyVolume,
            stationQueues,
            corporateProgress);
    }

    private sealed class KpiRow
    {
        public int TotalCases { get; init; }
        public int RegisteredCount { get; init; }
        public int InProgressCount { get; init; }
        public int ReadyForConclusionCount { get; init; }
        public int ConcludedLockedCount { get; init; }
        public int AmendedCount { get; init; }
        public int CancelledCount { get; init; }
        public int IndividualCaseCount { get; init; }
        public int CorporateCaseCount { get; init; }
        public decimal PackageRevenueTotal { get; init; }
    }

    private sealed class ClassificationRow
    {
        public short? FinalClassification { get; init; }
        public string PurposeType { get; init; } = string.Empty;
        public int Cnt { get; init; }
    }

    private sealed class DailyRow
    {
        public DateTime Date { get; init; }
        public int RegisteredCount { get; init; }
        public int ConcludedCount { get; init; }
    }

    private sealed class StationQueueRow
    {
        public Guid SpecialtyId { get; init; }
        public int PendingCount { get; init; }
        public int InProgressCount { get; init; }
    }

    private sealed class ContractProgressRow
    {
        public Guid ContractId { get; init; }
        public string ContractCode { get; init; } = string.Empty;
        public string CompanyName { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public int ExpectedHeadcount { get; init; }
        public int RegisteredCount { get; init; }
        public int CheckedInCount { get; init; }
        public int ConcludedCount { get; init; }
        public int CancelledCount { get; init; }
    }
}
