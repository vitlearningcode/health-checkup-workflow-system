using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Readiness;

internal sealed class CaseReadinessEvaluator(
    IDiagnosticOrderGateway diagnosticOrderGateway,
    ISpecialtyLookup specialtyLookup) : ICaseReadinessEvaluator
{
    public async Task<CaseReadinessDto> EvaluateAsync(
        ExamCase examCase,
        CancellationToken cancellationToken = default)
    {
        var hasValidVitals = HasValidVitalSigns(examCase.VitalSign);
        var missingVitals = examCase.RequiresVitals && !hasValidVitals;

        var requiredStations = examCase.Stations
            .Where(s => s.IsRequired)
            .ToList();

        var incompleteStations = requiredStations
            .Where(s => s.Status is not (StationStatuses.Completed or StationStatuses.Exempted))
            .ToList();

        var missingStationDtos = new List<MissingStationReadinessDto>(incompleteStations.Count);
        if (incompleteStations.Count > 0)
        {
            var specialtyIds = incompleteStations
                .Select(s => s.SpecialtyId)
                .Distinct()
                .ToArray();

            var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
            foreach (var station in incompleteStations)
            {
                specialties.TryGetValue(station.SpecialtyId, out var spec);
                missingStationDtos.Add(new MissingStationReadinessDto(
                    station.Id,
                    station.SpecialtyId,
                    spec?.Code ?? string.Empty,
                    spec?.Name ?? station.SpecialtyId.ToString(),
                    station.Status));
            }

            missingStationDtos = missingStationDtos
                .OrderBy(s => s.SpecialtyCode, StringComparer.Ordinal)
                .ThenBy(s => s.SpecialtyName, StringComparer.Ordinal)
                .ToList();
        }

        var diagSummary = await diagnosticOrderGateway.GetCaseReadinessSummaryAsync(examCase.Id, cancellationToken);
        var missingDiagnostics = diagSummary.PendingRequiredOrders
            .Select(d => new MissingDiagnosticReadinessDto(
                d.OrderId,
                d.DiagnosticServiceId,
                d.ServiceCode,
                d.ServiceNameSnapshot,
                d.Status))
            .ToList();

        var missingSummary = new List<string>();
        var isBillingEligible = examCase.BillingStatus is CaseBillingStatuses.Paid or CaseBillingStatuses.ContractDebt;
        var isStatusEligible = examCase.Status is not (ExamCaseStatuses.Registered or ExamCaseStatuses.Cancelled);

        if (!isBillingEligible)
        {
            missingSummary.Add("Hồ sơ chưa hoàn tất thanh toán hoặc xác nhận công nợ hợp đồng.");
        }

        if (examCase.Status == ExamCaseStatuses.Registered)
        {
            missingSummary.Add("Hồ sơ đang ở trạng thái REGISTERED, chưa mở khám.");
        }
        else if (examCase.Status == ExamCaseStatuses.Cancelled)
        {
            missingSummary.Add("Hồ sơ đã bị hủy.");
        }

        if (missingVitals)
        {
            missingSummary.Add("Chưa ghi nhận sinh hiệu & thể lực hợp lệ (vital_signs).");
        }

        foreach (var station in missingStationDtos)
        {
            missingSummary.Add($"Chưa hoàn tất chuyên khoa: {station.SpecialtyName} ({station.Status}).");
        }

        foreach (var diag in missingDiagnostics)
        {
            missingSummary.Add($"Chưa trả kết quả CLS: {diag.ServiceName} ({diag.Status}).");
        }

        var hasAnyWork = hasValidVitals || examCase.Stations.Count > 0 || diagSummary.TotalActiveOrdersCount > 0;
        if (!hasAnyWork)
        {
            missingSummary.Add("Hồ sơ chưa có hạng mục sinh hiệu, chuyên khoa hoặc cận lâm sàng nào.");
        }

        var completedOrExemptedStations = requiredStations.Count - incompleteStations.Count;
        var isReady = isBillingEligible
                      && isStatusEligible
                      && !missingVitals
                      && missingStationDtos.Count == 0
                      && missingDiagnostics.Count == 0
                      && hasAnyWork;

        return new CaseReadinessDto(
            examCase.Id,
            examCase.CaseCode,
            examCase.Status,
            isReady,
            examCase.RequiresVitals,
            hasValidVitals,
            missingVitals,
            requiredStations.Count,
            completedOrExemptedStations,
            missingStationDtos,
            diagSummary.TotalRequiredOrdersCount,
            diagSummary.ResultedRequiredOrdersCount,
            missingDiagnostics,
            missingSummary);
    }

    public async Task<CaseReadinessDto> EvaluateAndSyncStateAsync(
        ExamCase examCase,
        CancellationToken cancellationToken = default)
    {
        var readiness = await EvaluateAsync(examCase, cancellationToken);

        if (examCase.Status == ExamCaseStatuses.Amended)
        {
            examCase.MarkAmendmentChanged();
        }
        else if (examCase.Status is ExamCaseStatuses.InProgress or ExamCaseStatuses.ReadyForConclusion)
        {
            examCase.ApplyReadinessEvaluation(readiness.IsReady);
        }

        return readiness with { CaseStatus = examCase.Status };
    }

    private static bool HasValidVitalSigns(VitalSign? vitalSign) =>
        vitalSign is not null &&
        (vitalSign.HeightCm.HasValue ||
         vitalSign.WeightKg.HasValue ||
         vitalSign.PulseRate.HasValue ||
         vitalSign.SystolicBp.HasValue ||
         vitalSign.RespiratoryRate.HasValue ||
         vitalSign.TemperatureC.HasValue);
}
