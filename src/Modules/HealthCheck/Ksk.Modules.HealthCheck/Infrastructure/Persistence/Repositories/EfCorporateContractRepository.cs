using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfCorporateContractRepository(HealthCheckDbContext dbContext)
    : ICorporateContractRepository
{
    public async Task<IReadOnlyList<CorporateContract>> ListAsync(
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CorporateContract> query = dbContext.CorporateContracts
            .AsNoTracking()
            .Include(c => c.DefaultPackageMale)
            .Include(c => c.DefaultPackageFemale);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalized = status.Trim().ToUpperInvariant();
            query = query.Where(c => c.Status == normalized);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                EF.Functions.ILike(c.ContractCode, $"%{term}%") ||
                EF.Functions.ILike(c.CompanyName, $"%{term}%") ||
                EF.Functions.ILike(c.TaxCode, $"%{term}%"));
        }

        return await query
            .OrderByDescending(c => c.CreatedAt)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<CorporateContract?> GetByIdWithPackagesAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CorporateContracts
            .Include(c => c.DefaultPackageMale)
                .ThenInclude(p => p.TemplateVersion)
            .Include(c => c.DefaultPackageMale)
                .ThenInclude(p => p.Items)
            .Include(c => c.DefaultPackageFemale)
                .ThenInclude(p => p.TemplateVersion)
            .Include(c => c.DefaultPackageFemale)
                .ThenInclude(p => p.Items)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string contractCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CorporateContracts
            .AsNoTracking()
            .AnyAsync(
                c => c.ContractCode == contractCode && (!excludeId.HasValue || c.Id != excludeId.Value),
                cancellationToken);
    }

    public void Add(CorporateContract contract) => dbContext.CorporateContracts.Add(contract);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
