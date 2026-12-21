using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfConclusionRepository(HealthCheckDbContext dbContext) : IConclusionRepository
{
    public async Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(
        ConclusionQueueFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .Include(ec => ec.TemplateVersion)
            .Include(ec => ec.ServicePackage)
            .Include(ec => ec.CorporateContract)
            .Include(ec => ec.VitalSign)
            .Include(ec => ec.Stations)
                .ThenInclude(s => s.Observations)
            .Include(ec => ec.ConclusionVersions)
            .AsQueryable();

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Distinct(StringComparer.Ordinal).ToArray();
            query = query.Where(ec => statuses.Contains(ec.Status));
        }

        if (!string.IsNullOrWhiteSpace(filter.PurposeType))
        {
            var normalized = filter.PurposeType.Trim().ToUpperInvariant();
            query = query.Where(ec => ec.PurposeType == normalized);
        }

        if (filter.CorporateContractId.HasValue)
        {
            query = query.Where(ec => ec.CorporateContractId == filter.CorporateContractId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(ec =>
                EF.Functions.ILike(ec.CaseCode, $"%{term}%") ||
                EF.Functions.ILike(ec.Patient.CitizenId, $"%{term}%") ||
                EF.Functions.ILike(ec.Patient.FullName, $"%{term}%"));
        }

        return await query
            .OrderBy(ec => ec.Status == "READY_FOR_CONCLUSION" ? 0 : ec.Status == "AMENDED" ? 1 : 2)
            .ThenByDescending(ec => ec.RegisteredAt)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamCase?> GetCaseForConclusionAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamCases
            .Include(ec => ec.Patient)
            .Include(ec => ec.TemplateVersion)
            .Include(ec => ec.ServicePackage)
            .Include(ec => ec.CorporateContract)
            .Include(ec => ec.VitalSign)
            .Include(ec => ec.Stations)
                .ThenInclude(s => s.Observations)
            .Include(ec => ec.ConclusionVersions)
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);
    }

    public async Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(
        Guid templateVersionId,
        string? patientGender,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ClinicalParameterDefs
            .AsNoTracking()
            .Where(p => p.TemplateVersionId == templateVersionId);

        if (!string.IsNullOrWhiteSpace(patientGender))
        {
            var normalizedGender = patientGender.Trim().ToUpperInvariant();
            query = query.Where(p =>
                p.ApplicableGender == ApplicableGenders.All || p.ApplicableGender == normalizedGender);
        }

        return await query
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.ParamCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ClinicalParameterDef>>> GetTemplateParametersByTemplateIdsAsync(
        IReadOnlyCollection<Guid> templateVersionIds,
        CancellationToken cancellationToken = default)
    {
        if (templateVersionIds.Count == 0)
        {
            return new Dictionary<Guid, IReadOnlyList<ClinicalParameterDef>>();
        }

        var distinctIds = templateVersionIds.Distinct().ToArray();
        var parameters = await dbContext.ClinicalParameterDefs
            .AsNoTracking()
            .Where(p => distinctIds.Contains(p.TemplateVersionId))
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.ParamCode)
            .ToListAsync(cancellationToken);

        return parameters
            .GroupBy(p => p.TemplateVersionId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ClinicalParameterDef>)g.ToList());
    }

    public async Task<IReadOnlyList<AuditLog>> ListAuditLogsByEntityIdsAsync(
        IReadOnlyCollection<Guid> entityIds,
        CancellationToken cancellationToken = default)
    {
        if (entityIds.Count == 0)
        {
            return [];
        }

        var distinctIds = entityIds.Distinct().ToArray();
        return await dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => distinctIds.Contains(a.EntityId))
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Id)
            .Take(500)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> PatientExistsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Patients
            .AsNoTracking()
            .AnyAsync(p => p.Id == patientId, cancellationToken);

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

    public async Task SupersedeAndInsertConclusionAsync(
        ConclusionVersion? previousCurrentVersion,
        ConclusionVersion newVersion,
        CancellationToken cancellationToken = default)
    {
        // Trigger-safe save order for trg_conclusion_immutability & uq_conclusion_single_current:
        // 1. Flip previous version is_current TRUE -> FALSE and flush first.
        if (previousCurrentVersion is not null)
        {
            previousCurrentVersion.IsCurrent = false;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 2. Insert new current version referencing supersedes_id = previousCurrentVersion.Id.
        dbContext.ConclusionVersions.Add(newVersion);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
