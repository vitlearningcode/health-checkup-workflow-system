using Ksk.Modules.Diagnostics.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;

public sealed record DashboardKpiOverviewDto(
    int TotalCases,
    int RegisteredCount,
    int InProgressCount,
    int ReadyForConclusionCount,
    int ConcludedLockedCount,
    int AmendedCount,
    int CancelledCount,
    decimal CompletionRatePercent,
    int IndividualCaseCount,
    int CorporateCaseCount,
    decimal PackageRevenueTotal,
    decimal SupplementalStationValue,
    decimal SupplementalDiagnosticValue,
    decimal GatekeepingPaidRevenue,
    decimal GatekeepingCashRevenue,
    decimal GatekeepingBankTransferRevenue,
    decimal CorporateDebtTotal,
    decimal TotalProjectedValue);

public sealed record ClassificationDistributionItemDto(
    string Bucket,
    string Label,
    int Count);

public sealed record DailyVolumePointDto(
    DateOnly Date,
    int RegisteredCount,
    int ConcludedCount);

public sealed record SpecialtyQueueBottleneckDto(
    Guid SpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    int PendingCount,
    int InProgressCount,
    int WaitingTotal);

public sealed record CorporateContractProgressDto(
    Guid ContractId,
    string ContractCode,
    string CompanyName,
    string Status,
    int ExpectedHeadcount,
    int RegisteredCount,
    int CheckedInCount,
    int ConcludedCount,
    int CancelledCount,
    decimal ProgressPercent);

public sealed record HealthCheckDashboardRawData(
    IReadOnlyList<Guid> FilteredCaseIds,
    int TotalCases,
    int RegisteredCount,
    int InProgressCount,
    int ReadyForConclusionCount,
    int ConcludedLockedCount,
    int AmendedCount,
    int CancelledCount,
    int IndividualCaseCount,
    int CorporateCaseCount,
    decimal PackageRevenueTotal,
    decimal SupplementalStationValue,
    IReadOnlyDictionary<short, int> ClassificationCounts,
    int OnDemandConcludedCount,
    IReadOnlyList<DailyVolumePointDto> DailyVolume,
    IReadOnlyList<(Guid SpecialtyId, int PendingCount, int InProgressCount)> StationQueues,
    IReadOnlyList<CorporateContractProgressDto> CorporateProgress);

public sealed record DashboardOverviewDto(
    DateOnly FromDate,
    DateOnly ToDate,
    Guid? ContractId,
    DashboardKpiOverviewDto Kpis,
    IReadOnlyList<ClassificationDistributionItemDto> ClassificationDistribution,
    IReadOnlyList<DailyVolumePointDto> DailyTimeSeries,
    IReadOnlyList<SpecialtyQueueBottleneckDto> StationBottlenecks,
    IReadOnlyList<DiagnosticCategoryQueueMetricDto> DiagnosticBottlenecks,
    IReadOnlyList<CorporateContractProgressDto> CorporateContractsProgress);

public interface IDashboardReadQueries
{
    Task<HealthCheckDashboardRawData> GetHealthCheckMetricsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        Guid? contractId,
        CancellationToken cancellationToken = default);
}

public sealed record GetManagementDashboardOverviewQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? ContractId = null) : IRequest<Result<DashboardOverviewDto>>;
