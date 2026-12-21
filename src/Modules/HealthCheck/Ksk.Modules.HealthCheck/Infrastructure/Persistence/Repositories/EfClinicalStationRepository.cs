using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfClinicalStationRepository(HealthCheckDbContext dbContext) : IClinicalStationRepository
{
    public async Task<IReadOnlyList<StationExecution>> ListQueueStationsAsync(
        IReadOnlyCollection<Guid>? authorizedSpecialtyIds,
        Guid? specialtyId,
        string? stationStatus,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.StationExecutions
            .AsNoTracking()
            .Include(se => se.ExamCase)
                .ThenInclude(ec => ec.Patient)
            .Where(se =>
                se.ExamCase.Status == ExamCaseStatuses.InProgress ||
                se.ExamCase.Status == ExamCaseStatuses.Amended);

        if (authorizedSpecialtyIds is not null)
        {
            if (authorizedSpecialtyIds.Count == 0)
            {
                return [];
            }

            var allowed = authorizedSpecialtyIds.Distinct().ToArray();
            query = query.Where(se => allowed.Contains(se.SpecialtyId));
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(se => se.SpecialtyId == specialtyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(stationStatus))
        {
            var normalized = stationStatus.Trim().ToUpperInvariant();
            query = query.Where(se => se.Status == normalized);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(se =>
                EF.Functions.ILike(se.ExamCase.CaseCode, $"%{term}%") ||
                EF.Functions.ILike(se.ExamCase.Patient.CitizenId, $"%{term}%") ||
                EF.Functions.ILike(se.ExamCase.Patient.FullName, $"%{term}%"));
        }

        return await query
            .OrderBy(se => se.Status == StationStatuses.Completed || se.Status == StationStatuses.Exempted)
            .ThenBy(se => se.Status == StationStatuses.InProgress ? 0 : 1)
            .ThenByDescending(se => se.ExamCase.RegisteredAt)
            .ThenBy(se => se.OrderedAt)
            .Take(300)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamCase?> GetCaseWithStationsAndObservationsAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamCases
            .Include(ec => ec.Patient)
            .Include(ec => ec.TemplateVersion)
            .Include(ec => ec.VitalSign)
            .Include(ec => ec.Stations)
                .ThenInclude(s => s.Observations)
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);
    }

    public async Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(
        Guid templateVersionId,
        IReadOnlyCollection<Guid> specialtyIds,
        string patientGender,
        CancellationToken cancellationToken = default)
    {
        if (specialtyIds.Count == 0)
        {
            return [];
        }

        var distinctIds = specialtyIds.Distinct().ToArray();
        var normalizedGender = patientGender.Trim().ToUpperInvariant();

        return await dbContext.ClinicalParameterDefs
            .AsNoTracking()
            .Where(p =>
                p.TemplateVersionId == templateVersionId &&
                distinctIds.Contains(p.SpecialtyId) &&
                (p.ApplicableGender == ApplicableGenders.All || p.ApplicableGender == normalizedGender))
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.ParamCode)
            .ToListAsync(cancellationToken);
    }

    public void AddObservation(ClinicalObservation observation) =>
        dbContext.ClinicalObservations.Add(observation);

    public void RemoveObservations(IEnumerable<ClinicalObservation> observations) =>
        dbContext.ClinicalObservations.RemoveRange(observations);

    public void AddStation(StationExecution station) =>
        dbContext.StationExecutions.Add(station);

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

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
