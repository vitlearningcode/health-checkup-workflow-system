using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;

internal sealed class EfDiagnosticServiceRepository(DiagnosticsDbContext dbContext)
    : IDiagnosticServiceRepository
{
    public async Task<IReadOnlyList<DiagnosticService>> ListAsync(
        string? category,
        bool? activeOnly,
        string? search,
        CancellationToken cancellationToken = default)
    {
        IQueryable<DiagnosticService> query = dbContext.DiagnosticServices.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim().ToUpperInvariant();
            query = query.Where(d => d.Category == normalizedCategory);
        }

        if (activeOnly == true)
        {
            query = query.Where(d => d.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.ServiceCode, pattern) ||
                EF.Functions.ILike(d.ServiceName, pattern));
        }

        return await query
            .OrderBy(d => d.Category)
            .ThenBy(d => d.ServiceCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<DiagnosticService?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticServices
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByServiceCodeAsync(
        string serviceCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticServices
            .AsNoTracking()
            .AnyAsync(
                d => d.ServiceCode == serviceCode && (!excludeId.HasValue || d.Id != excludeId.Value),
                cancellationToken);
    }

    public void Add(DiagnosticService service)
    {
        dbContext.DiagnosticServices.Add(service);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
