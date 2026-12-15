using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfExamTemplateRepository(HealthCheckDbContext dbContext) : IExamTemplateRepository
{
    public async Task<IReadOnlyList<(ExamTemplateVersion Template, int ParameterCount)>> ListWithParameterCountsAsync(
        string? formCode,
        string? status,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ExamTemplateVersion> query = dbContext.ExamTemplateVersions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(formCode))
        {
            var normalizedFormCode = formCode.Trim().ToUpperInvariant();
            query = query.Where(t => t.FormCode == normalizedFormCode);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(t => t.Status == normalizedStatus);
        }

        var rows = await query
            .OrderBy(t => t.FormCode)
            .ThenByDescending(t => t.VersionNo)
            .Select(t => new
            {
                Template = t,
                ParameterCount = t.Parameters.Count()
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => (r.Template, r.ParameterCount))
            .ToList();
    }

    public async Task<ExamTemplateVersion?> GetByIdWithParametersAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamTemplateVersions
            .Include(t => t.Parameters)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<ExamTemplateVersion?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamTemplateVersions
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamTemplateVersions
            .AsNoTracking()
            .AnyAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByFormCodeAndVersionAsync(
        string formCode,
        short versionNo,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamTemplateVersions
            .AsNoTracking()
            .AnyAsync(t => t.FormCode == formCode && t.VersionNo == versionNo, cancellationToken);
    }

    public async Task<short> GetMaxVersionNoAsync(
        string formCode,
        CancellationToken cancellationToken = default)
    {
        var maxVersion = await dbContext.ExamTemplateVersions
            .AsNoTracking()
            .Where(t => t.FormCode == formCode)
            .Select(t => (short?)t.VersionNo)
            .MaxAsync(cancellationToken);

        return maxVersion ?? 0;
    }

    public async Task<ExamTemplateVersion?> GetActiveByFormCodeAsync(
        string formCode,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamTemplateVersions
            .FirstOrDefaultAsync(
                t => t.FormCode == formCode && t.Status == TemplateStatuses.Active,
                cancellationToken);
    }

    public async Task<ClinicalParameterDef?> GetParameterByIdAsync(
        Guid templateVersionId,
        Guid parameterId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ClinicalParameterDefs
            .FirstOrDefaultAsync(
                p => p.Id == parameterId && p.TemplateVersionId == templateVersionId,
                cancellationToken);
    }

    public async Task<bool> ParamCodeExistsAsync(
        Guid templateVersionId,
        string paramCode,
        Guid? excludeParameterId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ClinicalParameterDefs
            .AsNoTracking()
            .AnyAsync(
                p => p.TemplateVersionId == templateVersionId &&
                     p.ParamCode == paramCode &&
                     (!excludeParameterId.HasValue || p.Id != excludeParameterId.Value),
                cancellationToken);
    }

    public void Add(ExamTemplateVersion template)
    {
        dbContext.ExamTemplateVersions.Add(template);
    }

    public void AddParameter(ClinicalParameterDef parameter)
    {
        dbContext.ClinicalParameterDefs.Add(parameter);
    }

    public void RemoveParameter(ClinicalParameterDef parameter)
    {
        dbContext.ClinicalParameterDefs.Remove(parameter);
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is not null)
        {
            await operation(cancellationToken);
            return;
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
