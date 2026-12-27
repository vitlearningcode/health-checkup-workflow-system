using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;

internal sealed class GetManagementDashboardOverviewQueryHandler(
    IDashboardReadQueries dashboardReadQueries,
    IBillingReportingGateway billingReportingGateway,
    IDiagnosticsReportingGateway diagnosticsReportingGateway,
    ISpecialtyLookup specialtyLookup,
    IClock clock)
    : IRequestHandler<GetManagementDashboardOverviewQuery, Result<DashboardOverviewDto>>
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<Result<DashboardOverviewDto>> Handle(
        GetManagementDashboardOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var todayLocal = DateOnly.FromDateTime(clock.UtcNow.ToOffset(VietnamOffset).DateTime);
        var toDate = request.ToDate ?? todayLocal;
        var fromDate = request.FromDate ?? toDate.AddDays(-29);

        if (fromDate > toDate)
        {
            return Error.Validation(
                "Dashboard.InvalidDateRange",
                "Ngày bắt đầu (fromDate) phải nhỏ hơn hoặc bằng ngày kết thúc (toDate).");
        }

        if (toDate.DayNumber - fromDate.DayNumber > 366)
        {
            return Error.Validation(
                "Dashboard.DateRangeTooLarge",
                "Khoảng thời gian thống kê tối đa là 366 ngày.");
        }

        var fromUtc = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), VietnamOffset).ToUniversalTime();
        var toUtc = new DateTimeOffset(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), VietnamOffset).ToUniversalTime();

        var kskData = await dashboardReadQueries.GetHealthCheckMetricsAsync(
            fromUtc,
            toUtc,
            request.ContractId,
            cancellationToken);

        IReadOnlyCollection<Guid>? caseIdFilter = request.ContractId.HasValue
            ? kskData.FilteredCaseIds
            : null;

        var billingSummary = await billingReportingGateway.GetRevenueSummaryAsync(
            fromUtc,
            toUtc,
            caseIdFilter,
            cancellationToken);

        var diagnosticsSummary = await diagnosticsReportingGateway.GetReportingSummaryAsync(
            fromUtc,
            toUtc,
            caseIdFilter,
            cancellationToken);

        var allSpecialties = await specialtyLookup.ListAllSpecialtiesAsync(cancellationToken);
        var specialtyMap = allSpecialties.ToDictionary(s => s.Id);

        var activeCasesTotal = kskData.TotalCases - kskData.CancelledCount;
        var completionRate = activeCasesTotal > 0
            ? Math.Round((decimal)kskData.ConcludedLockedCount * 100m / activeCasesTotal, 1, MidpointRounding.AwayFromZero)
            : 0m;

        var kpis = new DashboardKpiOverviewDto(
            TotalCases: kskData.TotalCases,
            RegisteredCount: kskData.RegisteredCount,
            InProgressCount: kskData.InProgressCount,
            ReadyForConclusionCount: kskData.ReadyForConclusionCount,
            ConcludedLockedCount: kskData.ConcludedLockedCount,
            AmendedCount: kskData.AmendedCount,
            CancelledCount: kskData.CancelledCount,
            CompletionRatePercent: completionRate,
            IndividualCaseCount: kskData.IndividualCaseCount,
            CorporateCaseCount: kskData.CorporateCaseCount,
            PackageRevenueTotal: kskData.PackageRevenueTotal,
            SupplementalStationValue: kskData.SupplementalStationValue,
            SupplementalDiagnosticValue: diagnosticsSummary.SupplementalDiagnosticValue,
            GatekeepingPaidRevenue: billingSummary.ConfirmedTotalPaidRevenue,
            GatekeepingCashRevenue: billingSummary.ConfirmedCashRevenue,
            GatekeepingBankTransferRevenue: billingSummary.ConfirmedBankTransferRevenue,
            CorporateDebtTotal: billingSummary.ConfirmedCorporateDebtTotal,
            TotalProjectedValue: kskData.PackageRevenueTotal
                                 + kskData.SupplementalStationValue
                                 + diagnosticsSummary.SupplementalDiagnosticValue);

        var distribution = new List<ClassificationDistributionItemDto>(6);
        var romanLabels = new[] { "Loại I", "Loại II", "Loại III", "Loại IV", "Loại V" };
        for (short cls = 1; cls <= 5; cls++)
        {
            distribution.Add(new ClassificationDistributionItemDto(
                Bucket: $"CLASS_{cls}",
                Label: romanLabels[cls - 1],
                Count: kskData.ClassificationCounts.GetValueOrDefault(cls, 0)));
        }

        distribution.Add(new ClassificationDistributionItemDto(
            Bucket: "ON_DEMAND",
            Label: "Khám theo yêu cầu (ON_DEMAND)",
            Count: kskData.OnDemandConcludedCount));

        var bottlenecks = kskData.StationQueues
            .Select(q =>
            {
                specialtyMap.TryGetValue(q.SpecialtyId, out var spec);
                return new SpecialtyQueueBottleneckDto(
                    q.SpecialtyId,
                    spec?.Code ?? string.Empty,
                    spec?.Name ?? q.SpecialtyId.ToString(),
                    q.PendingCount,
                    q.InProgressCount,
                    q.PendingCount + q.InProgressCount);
            })
            .OrderByDescending(b => b.WaitingTotal)
            .ThenBy(b => b.SpecialtyCode, StringComparer.Ordinal)
            .ToList();

        return new DashboardOverviewDto(
            FromDate: fromDate,
            ToDate: toDate,
            ContractId: request.ContractId,
            Kpis: kpis,
            ClassificationDistribution: distribution,
            DailyTimeSeries: kskData.DailyVolume,
            StationBottlenecks: bottlenecks,
            DiagnosticBottlenecks: diagnosticsSummary.CategoryMetrics,
            CorporateContractsProgress: kskData.CorporateProgress);
    }
}
