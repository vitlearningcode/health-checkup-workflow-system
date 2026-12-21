using System.Globalization;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfExamCaseRepository(HealthCheckDbContext dbContext) : IExamCaseRepository
{
    public async Task<IReadOnlyList<ExamCase>> ListAsync(
        ExamCaseListFilter filter,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ExamCase> query = dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .Include(ec => ec.TemplateVersion)
            .Include(ec => ec.ServicePackage)
            .Include(ec => ec.Stations);

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            var normalized = filter.Status.Trim().ToUpperInvariant();
            query = query.Where(ec => ec.Status == normalized);
        }

        if (!string.IsNullOrWhiteSpace(filter.ExamMode))
        {
            var normalized = filter.ExamMode.Trim().ToUpperInvariant();
            query = query.Where(ec => ec.ExamMode == normalized);
        }

        if (!string.IsNullOrWhiteSpace(filter.PurposeType))
        {
            var normalized = filter.PurposeType.Trim().ToUpperInvariant();
            query = query.Where(ec => ec.PurposeType == normalized);
        }

        if (!string.IsNullOrWhiteSpace(filter.BillingStatus))
        {
            var normalized = filter.BillingStatus.Trim().ToUpperInvariant();
            query = query.Where(ec => ec.BillingStatus == normalized);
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
            .OrderByDescending(ec => ec.RegisteredAt)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamCase?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamCases
            .Include(ec => ec.Patient)
            .Include(ec => ec.TemplateVersion)
            .Include(ec => ec.ServicePackage)
            .Include(ec => ec.VitalSign)
            .Include(ec => ec.Stations)
            .FirstOrDefaultAsync(ec => ec.Id == id, cancellationToken);
    }

    public async Task<bool> HasOpenCaseForPurposeAsync(
        Guid patientId,
        string purposeType,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamCases
            .AsNoTracking()
            .AnyAsync(
                ec => ec.PatientId == patientId &&
                      ec.PurposeType == purposeType &&
                      (ec.Status == ExamCaseStatuses.Registered ||
                       ec.Status == ExamCaseStatuses.InProgress ||
                       ec.Status == ExamCaseStatuses.ReadyForConclusion),
                cancellationToken);
    }

    public async Task<bool> HasActiveCaseInContractAsync(
        Guid corporateContractId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamCases
            .AsNoTracking()
            .AnyAsync(
                ec => ec.CorporateContractId == corporateContractId &&
                      ec.PatientId == patientId &&
                      ec.Status != ExamCaseStatuses.Cancelled,
                cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetActiveCitizenIdsInContractAsync(
        Guid corporateContractId,
        CancellationToken cancellationToken = default)
    {
        var citizenIds = await dbContext.ExamCases
            .AsNoTracking()
            .Where(ec => ec.CorporateContractId == corporateContractId && ec.Status != ExamCaseStatuses.Cancelled)
            .Select(ec => ec.Patient.CitizenId)
            .ToListAsync(cancellationToken);

        return citizenIds.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<IReadOnlySet<Guid>> GetPatientIdsWithOpenCaseForPurposeAsync(
        IReadOnlyCollection<Guid> patientIds,
        string purposeType,
        CancellationToken cancellationToken = default)
    {
        if (patientIds.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var distinctIds = patientIds.Distinct().ToArray();
        var openIds = await dbContext.ExamCases
            .AsNoTracking()
            .Where(ec =>
                distinctIds.Contains(ec.PatientId) &&
                ec.PurposeType == purposeType &&
                (ec.Status == ExamCaseStatuses.Registered ||
                 ec.Status == ExamCaseStatuses.InProgress ||
                 ec.Status == ExamCaseStatuses.ReadyForConclusion))
            .Select(ec => ec.PatientId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return openIds.ToHashSet();
    }

    public async Task<IReadOnlyList<string>> GenerateNextCaseCodesAsync(
        int year,
        int count,
        CancellationToken cancellationToken = default)
    {
        if (count <= 0)
        {
            return [];
        }

        var suffix = $"/GKSK-{year}";
        var existingCodes = await dbContext.ExamCases
            .AsNoTracking()
            .Where(ec => ec.CaseCode.EndsWith(suffix))
            .Select(ec => ec.CaseCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in existingCodes)
        {
            var slashIndex = code.IndexOf('/');
            if (slashIndex > 0 &&
                int.TryParse(code[..slashIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) &&
                parsed > maxSeq)
            {
                maxSeq = parsed;
            }
        }

        var result = new List<string>(count);
        for (var i = 1; i <= count; i++)
        {
            result.Add($"{maxSeq + i:D4}{suffix}");
        }

        return result;
    }

    public void Add(ExamCase examCase) => dbContext.ExamCases.Add(examCase);

    public void AddStations(IEnumerable<StationExecution> stations) => dbContext.StationExecutions.AddRange(stations);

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
