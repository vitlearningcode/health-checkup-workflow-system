using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfVitalSignsRepository(HealthCheckDbContext dbContext) : IVitalSignsRepository
{
    public async Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(
        bool? measuredOnly,
        bool? pendingOnly,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .Include(ec => ec.ServicePackage)
            .Include(ec => ec.VitalSign)
            .Where(ec =>
                (ec.Status == ExamCaseStatuses.InProgress || ec.Status == ExamCaseStatuses.Amended) &&
                (ec.RequiresVitals || ec.VitalSign != null));

        if (measuredOnly == true)
        {
            query = query.Where(ec => ec.VitalSign != null);
        }
        else if (pendingOnly == true)
        {
            query = query.Where(ec => ec.VitalSign == null);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(ec =>
                EF.Functions.ILike(ec.CaseCode, $"%{term}%") ||
                EF.Functions.ILike(ec.Patient.CitizenId, $"%{term}%") ||
                EF.Functions.ILike(ec.Patient.FullName, $"%{term}%"));
        }

        return await query
            .OrderBy(ec => ec.VitalSign != null)
            .ThenByDescending(ec => ec.RegisteredAt)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamCase?> GetCaseWithVitalsAndStationsAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamCases
            .Include(ec => ec.Patient)
            .Include(ec => ec.VitalSign)
            .Include(ec => ec.Stations)
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);
    }

    public void AddVitalSign(VitalSign vitalSign) => dbContext.VitalSigns.Add(vitalSign);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
