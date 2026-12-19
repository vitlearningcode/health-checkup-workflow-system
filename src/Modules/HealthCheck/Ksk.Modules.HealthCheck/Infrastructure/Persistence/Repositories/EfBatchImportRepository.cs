using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfBatchImportRepository(HealthCheckDbContext dbContext)
    : IBatchImportRepository
{
    public async Task<BatchImportJob?> GetByIdWithDetailsAsync(
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.BatchImportJobs
            .Include(j => j.CorporateContract)
                .ThenInclude(c => c.DefaultPackageMale)
                    .ThenInclude(p => p.TemplateVersion)
            .Include(j => j.CorporateContract)
                .ThenInclude(c => c.DefaultPackageMale)
                    .ThenInclude(p => p.Items)
            .Include(j => j.CorporateContract)
                .ThenInclude(c => c.DefaultPackageFemale)
                    .ThenInclude(p => p.TemplateVersion)
            .Include(j => j.CorporateContract)
                .ThenInclude(c => c.DefaultPackageFemale)
                    .ThenInclude(p => p.Items)
            .Include(j => j.Rows)
            .FirstOrDefaultAsync(j => j.Id == batchId, cancellationToken);
    }

    public async Task<bool> ExistsActiveByHashAsync(
        Guid corporateContractId,
        string fileHashSha256,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.BatchImportJobs
            .AsNoTracking()
            .AnyAsync(
                j => j.CorporateContractId == corporateContractId &&
                     j.FileHashSha256 == fileHashSha256 &&
                     j.Status != BatchImportJobStatuses.Failed &&
                     j.Status != BatchImportJobStatuses.Cancelled,
                cancellationToken);
    }

    public void AddJob(BatchImportJob job) => dbContext.BatchImportJobs.Add(job);

    public void AddRows(IEnumerable<BatchImportRow> rows) => dbContext.BatchImportRows.AddRange(rows);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
