using System.Globalization;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.Diagnostics.Domain;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;

internal sealed class EfDiagnosticOrderGateway(
    DiagnosticsDbContext dbContext,
    IClock clock) : IDiagnosticOrderGateway
{
    public async Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(
        CreateInitialDiagnosticOrdersRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0)
        {
            return Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>([]);
        }

        var distinctServiceIds = request.Items
            .Select(i => i.DiagnosticServiceId)
            .Distinct()
            .ToArray();

        if (distinctServiceIds.Length != request.Items.Count)
        {
            return Error.Validation(
                "Diagnostics.DuplicateOrderItem",
                "Danh sách chỉ định cận lâm sàng ban đầu chứa dịch vụ bị trùng lặp.");
        }

        var services = await dbContext.DiagnosticServices
            .AsNoTracking()
            .Where(s => distinctServiceIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        foreach (var item in request.Items)
        {
            if (!DiagnosticOrderSources.All.Contains(item.OrderSource))
            {
                return Error.Validation(
                    "Diagnostics.InvalidOrderSource",
                    $"Nguồn chỉ định '{item.OrderSource}' không hợp lệ.");
            }

            if (!services.TryGetValue(item.DiagnosticServiceId, out var service))
            {
                return Error.NotFound(
                    "Diagnostics.ServiceNotFound",
                    $"Không tìm thấy dịch vụ cận lâm sàng '{item.DiagnosticServiceId}'.");
            }

            if (!service.IsActive)
            {
                return Error.Unprocessable(
                    "Diagnostics.ServiceInactive",
                    $"Dịch vụ cận lâm sàng '{service.ServiceName}' đang ngừng sử dụng.");
            }
        }

        var now = clock.UtcNow;
        var normalizedGender = request.PatientGender.Trim().ToUpperInvariant();
        var orders = new List<DiagnosticOrder>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var service = services[item.DiagnosticServiceId];
            var priceSnapshot = item.OrderSource == DiagnosticOrderSources.PackageMandatory
                ? 0m
                : item.PriceSnapshotOverride ?? service.DefaultPrice;

            var order = new DiagnosticOrder
            {
                Id = Guid.NewGuid(),
                ExamCaseId = request.ExamCaseId,
                OrderedFromStationId = null,
                DiagnosticServiceId = service.Id,
                ServiceNameSnapshot = service.ServiceName,
                PriceSnapshot = priceSnapshot,
                UnitSnapshot = service.Unit,
                RefRangeSnapshot = BuildRefRangeSnapshot(service, normalizedGender),
                OrderSource = item.OrderSource,
                IsRequired = item.IsRequired,
                Status = DiagnosticOrderStatuses.Ordered,
                AbnormalFlag = DiagnosticAbnormalFlags.Normal,
                OrderedBy = request.OrderedByUserId,
                OrderedAt = now,
                UpdatedAt = now,
                RowVersion = 1
            };

            orders.Add(order);
            dbContext.DiagnosticOrders.Add(order);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var dtos = orders
            .Select(order => ToSummaryDto(order, services[order.DiagnosticServiceId]))
            .ToList();

        return Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>(dtos);
    }

    public async Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticOrders
            .AsNoTracking()
            .Where(o => o.ExamCaseId == examCaseId)
            .OrderBy(o => o.OrderedAt)
            .ThenBy(o => o.ServiceNameSnapshot)
            .Select(o => new DiagnosticOrderSummaryDto(
                o.Id,
                o.ExamCaseId,
                o.OrderedFromStationId,
                o.DiagnosticServiceId,
                o.DiagnosticService != null ? o.DiagnosticService.ServiceCode : string.Empty,
                o.DiagnosticService != null ? o.DiagnosticService.Category : string.Empty,
                o.ServiceNameSnapshot,
                o.PriceSnapshot,
                o.UnitSnapshot,
                o.RefRangeSnapshot,
                o.OrderSource,
                o.IsRequired,
                o.Status,
                o.ResultNumeric,
                o.ResultText,
                o.ResultDetailsJson,
                o.AbnormalFlag,
                o.AttachmentUrl,
                o.OrderedBy,
                o.OrderedAt,
                o.ResultedBy,
                o.ResultedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(
        IReadOnlyCollection<Guid> examCaseIds,
        CancellationToken cancellationToken = default)
    {
        if (examCaseIds.Count == 0)
        {
            return new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>();
        }

        var distinctIds = examCaseIds.Distinct().ToArray();

        var orders = await dbContext.DiagnosticOrders
            .AsNoTracking()
            .Where(o => distinctIds.Contains(o.ExamCaseId))
            .OrderBy(o => o.OrderedAt)
            .ThenBy(o => o.ServiceNameSnapshot)
            .Select(o => new DiagnosticOrderSummaryDto(
                o.Id,
                o.ExamCaseId,
                o.OrderedFromStationId,
                o.DiagnosticServiceId,
                o.DiagnosticService != null ? o.DiagnosticService.ServiceCode : string.Empty,
                o.DiagnosticService != null ? o.DiagnosticService.Category : string.Empty,
                o.ServiceNameSnapshot,
                o.PriceSnapshot,
                o.UnitSnapshot,
                o.RefRangeSnapshot,
                o.OrderSource,
                o.IsRequired,
                o.Status,
                o.ResultNumeric,
                o.ResultText,
                o.ResultDetailsJson,
                o.AbnormalFlag,
                o.AttachmentUrl,
                o.OrderedBy,
                o.OrderedAt,
                o.ResultedBy,
                o.ResultedAt))
            .ToListAsync(cancellationToken);

        return orders
            .GroupBy(o => o.ExamCaseId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<DiagnosticOrderSummaryDto>)g.ToList());
    }

    public async Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var activeOrders = await dbContext.DiagnosticOrders
            .AsNoTracking()
            .Where(o => o.ExamCaseId == examCaseId && o.Status != DiagnosticOrderStatuses.Cancelled)
            .OrderBy(o => o.OrderedAt)
            .ThenBy(o => o.ServiceNameSnapshot)
            .Select(o => new
            {
                o.Id,
                o.DiagnosticServiceId,
                ServiceCode = o.DiagnosticService != null ? o.DiagnosticService.ServiceCode : string.Empty,
                Category = o.DiagnosticService != null ? o.DiagnosticService.Category : string.Empty,
                o.ServiceNameSnapshot,
                o.IsRequired,
                o.Status,
                o.ResultNumeric,
                o.ResultText,
                o.UnitSnapshot,
                o.RefRangeSnapshot,
                o.AbnormalFlag
            })
            .ToListAsync(cancellationToken);

        var requiredOrders = activeOrders.Where(o => o.IsRequired).ToList();
        var pendingRequired = requiredOrders
            .Where(o => o.Status != DiagnosticOrderStatuses.Resulted)
            .Select(o => new PendingRequiredDiagnosticDto(
                o.Id,
                o.DiagnosticServiceId,
                o.ServiceCode,
                o.ServiceNameSnapshot,
                o.Status))
            .ToList();

        var abnormalOrders = activeOrders
            .Where(o =>
                o.Status == DiagnosticOrderStatuses.Resulted &&
                o.AbnormalFlag != DiagnosticAbnormalFlags.Normal)
            .Select(o => new AbnormalDiagnosticOrderDto(
                o.Id,
                o.DiagnosticServiceId,
                o.ServiceCode,
                o.Category,
                o.ServiceNameSnapshot,
                o.ResultNumeric,
                o.ResultText,
                o.UnitSnapshot,
                o.RefRangeSnapshot,
                o.AbnormalFlag))
            .ToList();

        var resultedRequiredCount = requiredOrders.Count - pendingRequired.Count;

        return new DiagnosticCaseReadinessSummaryDto(
            examCaseId,
            activeOrders.Count,
            requiredOrders.Count,
            resultedRequiredCount,
            pendingRequired.Count,
            pendingRequired,
            abnormalOrders);
    }

    public async Task CancelPendingOrdersByExamCaseAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var pendingOrders = await dbContext.DiagnosticOrders
            .Where(o => o.ExamCaseId == examCaseId && o.Status == DiagnosticOrderStatuses.Ordered)
            .ToListAsync(cancellationToken);

        if (pendingOrders.Count == 0)
        {
            return;
        }

        var now = clock.UtcNow;
        foreach (var order in pendingOrders)
        {
            order.Cancel(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    internal static string? BuildRefRangeSnapshot(DiagnosticService service, string gender)
    {
        var (min, max) = gender == "FEMALE"
            ? (service.RefMinFemale ?? service.RefMinMale, service.RefMaxFemale ?? service.RefMaxMale)
            : (service.RefMinMale, service.RefMaxMale);

        string? result = null;
        if (min.HasValue && max.HasValue)
        {
            var minStr = min.Value.ToString("0.####", CultureInfo.InvariantCulture);
            var maxStr = max.Value.ToString("0.####", CultureInfo.InvariantCulture);
            result = string.IsNullOrWhiteSpace(service.Unit)
                ? $"{minStr} - {maxStr}"
                : $"{minStr} - {maxStr} {service.Unit}";
        }
        else if (min.HasValue)
        {
            var minStr = min.Value.ToString("0.####", CultureInfo.InvariantCulture);
            result = string.IsNullOrWhiteSpace(service.Unit)
                ? $">= {minStr}"
                : $">= {minStr} {service.Unit}";
        }
        else if (max.HasValue)
        {
            var maxStr = max.Value.ToString("0.####", CultureInfo.InvariantCulture);
            result = string.IsNullOrWhiteSpace(service.Unit)
                ? $"<= {maxStr}"
                : $"<= {maxStr} {service.Unit}";
        }
        else if (!string.IsNullOrWhiteSpace(service.RefTextNormal))
        {
            result = service.RefTextNormal;
        }
        else if (service.ResultDataType == DiagnosticResultDataTypes.Numeric)
        {
            result = "Theo ngưỡng tham chiếu phòng xét nghiệm";
        }

        return result is not null && result.Length > 150 ? result[..150] : result;
    }

    private static DiagnosticOrderSummaryDto ToSummaryDto(DiagnosticOrder order, DiagnosticService service) =>
        new(
            order.Id,
            order.ExamCaseId,
            order.OrderedFromStationId,
            order.DiagnosticServiceId,
            service.ServiceCode,
            service.Category,
            order.ServiceNameSnapshot,
            order.PriceSnapshot,
            order.UnitSnapshot,
            order.RefRangeSnapshot,
            order.OrderSource,
            order.IsRequired,
            order.Status,
            order.ResultNumeric,
            order.ResultText,
            order.ResultDetailsJson,
            order.AbnormalFlag,
            order.AttachmentUrl,
            order.OrderedBy,
            order.OrderedAt,
            order.ResultedBy,
            order.ResultedAt);
}
