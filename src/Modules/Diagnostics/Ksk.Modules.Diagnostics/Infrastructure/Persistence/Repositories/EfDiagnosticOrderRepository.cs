using Ksk.Modules.Diagnostics.Domain;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;

internal sealed class EfDiagnosticOrderRepository(DiagnosticsDbContext dbContext) : IDiagnosticOrderRepository
{
    public async Task<IReadOnlyList<DiagnosticOrder>> ListQueueAsync(
        IReadOnlyCollection<Guid> allowedExamCaseIds,
        string? category,
        string? status,
        CancellationToken cancellationToken = default)
    {
        if (allowedExamCaseIds.Count == 0)
        {
            return [];
        }

        var distinctCaseIds = allowedExamCaseIds.Distinct().ToArray();
        var query = dbContext.DiagnosticOrders
            .AsNoTracking()
            .Include(o => o.DiagnosticService)
            .Where(o => distinctCaseIds.Contains(o.ExamCaseId));

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim().ToUpperInvariant();
            query = query.Where(o => o.DiagnosticService != null && o.DiagnosticService.Category == normalizedCategory);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(o => o.Status == normalizedStatus);
        }

        return await query
            .OrderBy(o => o.Status != DiagnosticOrderStatuses.Ordered)
            .ThenBy(o => o.Status == DiagnosticOrderStatuses.Cancelled)
            .ThenByDescending(o => o.OrderedAt)
            .Take(300)
            .ToListAsync(cancellationToken);
    }

    public async Task<DiagnosticOrder?> GetByIdWithServiceAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticOrders
            .Include(o => o.DiagnosticService)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<bool> HasPendingOrderAsync(
        Guid examCaseId,
        Guid diagnosticServiceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticOrders
            .AsNoTracking()
            .AnyAsync(
                o => o.ExamCaseId == examCaseId &&
                     o.DiagnosticServiceId == diagnosticServiceId &&
                     o.Status == DiagnosticOrderStatuses.Ordered,
                cancellationToken);
    }

    public void Add(DiagnosticOrder order) => dbContext.DiagnosticOrders.Add(order);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
