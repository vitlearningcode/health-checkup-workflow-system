using Ksk.Modules.Diagnostics.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;

internal sealed class EfDiagnosticServiceLookup(DiagnosticsDbContext dbContext)
    : IDiagnosticServiceLookup
{
    public async Task<DiagnosticServiceLookupDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticServices
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DiagnosticServiceLookupDto(
                d.Id,
                d.ServiceCode,
                d.ServiceName,
                d.Category,
                d.ResultDataType,
                d.Unit,
                d.DefaultPrice,
                d.IsActive))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, DiagnosticServiceLookupDto>();
        }

        var distinctIds = ids.Distinct().ToArray();
        var items = await dbContext.DiagnosticServices
            .AsNoTracking()
            .Where(d => distinctIds.Contains(d.Id))
            .Select(d => new DiagnosticServiceLookupDto(
                d.Id,
                d.ServiceCode,
                d.ServiceName,
                d.Category,
                d.ResultDataType,
                d.Unit,
                d.DefaultPrice,
                d.IsActive))
            .ToListAsync(cancellationToken);

        return items.ToDictionary(d => d.Id);
    }

    public async Task<bool> ExistsActiveAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DiagnosticServices
            .AsNoTracking()
            .AnyAsync(d => d.Id == id && d.IsActive, cancellationToken);
    }
}
