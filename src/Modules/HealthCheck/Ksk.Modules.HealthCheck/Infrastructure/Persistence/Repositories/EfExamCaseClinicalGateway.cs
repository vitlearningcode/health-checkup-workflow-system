using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfExamCaseClinicalGateway(
    HealthCheckDbContext dbContext,
    IDiagnosticOrderGateway diagnosticOrderGateway) : IExamCaseClinicalGateway
{
    public async Task<ExamCaseClinicalSnapshotDto?> GetCaseSnapshotAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var examCase = await dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);

        return examCase is null ? null : ToSnapshot(examCase);
    }

    public async Task<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>> GetCasesByIdsAsync(
        IReadOnlyCollection<Guid> examCaseIds,
        CancellationToken cancellationToken = default)
    {
        if (examCaseIds.Count == 0)
        {
            return new Dictionary<Guid, ExamCaseClinicalSnapshotDto>();
        }

        var distinctIds = examCaseIds.Distinct().ToArray();
        var cases = await dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .Where(ec => distinctIds.Contains(ec.Id))
            .ToListAsync(cancellationToken);

        return cases.ToDictionary(ec => ec.Id, ToSnapshot);
    }

    public async Task<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>> GetActiveQueueCasesAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .Where(ec =>
                ec.Status == ExamCaseStatuses.InProgress ||
                ec.Status == ExamCaseStatuses.ReadyForConclusion ||
                ec.Status == ExamCaseStatuses.Amended);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(ec =>
                EF.Functions.ILike(ec.CaseCode, $"%{term}%") ||
                EF.Functions.ILike(ec.Patient.CitizenId, $"%{term}%") ||
                EF.Functions.ILike(ec.Patient.FullName, $"%{term}%"));
        }

        var cases = await query
            .OrderByDescending(ec => ec.RegisteredAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        return cases.ToDictionary(ec => ec.Id, ToSnapshot);
    }

    public async Task<Result<ExamCaseClinicalSnapshotDto>> ValidateCaseForClinicalActionAsync(
        Guid examCaseId,
        Guid? orderedFromStationId = null,
        CancellationToken cancellationToken = default)
    {
        var examCase = await dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{examCaseId}'.");
        }

        var editableResult = examCase.EnsureEditableForClinicalExam();
        if (editableResult.IsFailure)
        {
            return editableResult.Error;
        }

        if (orderedFromStationId.HasValue)
        {
            var stationExists = await dbContext.StationExecutions
                .AsNoTracking()
                .AnyAsync(
                    s => s.Id == orderedFromStationId.Value && s.ExamCaseId == examCaseId,
                    cancellationToken);

            if (!stationExists)
            {
                return Error.NotFound(
                    "ClinicalStation.NotFound",
                    $"Không tìm thấy trạm khám nguồn '{orderedFromStationId.Value}' thuộc hồ sơ '{examCase.CaseCode}'.");
            }
        }

        return ToSnapshot(examCase);
    }

    public async Task<Result> NotifySupplementalDiagnosticOrderedAsync(
        Guid examCaseId,
        bool isRequired,
        CancellationToken cancellationToken = default)
    {
        var examCase = await dbContext.ExamCases
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{examCaseId}'.");
        }

        var editableResult = examCase.EnsureEditableForClinicalExam();
        if (editableResult.IsFailure)
        {
            return editableResult;
        }

        var changed = false;
        if (examCase.Status == ExamCaseStatuses.ReadyForConclusion && isRequired)
        {
            examCase.RollbackReadyToInProgress();
            changed = true;
        }
        else if (examCase.Status == ExamCaseStatuses.Amended && !examCase.AmendmentHasChanges)
        {
            examCase.MarkAmendmentChanged();
            changed = true;
        }

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> NotifyDiagnosticOrderUpdatedAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var examCase = await dbContext.ExamCases
            .Include(ec => ec.VitalSign)
            .Include(ec => ec.Stations)
            .FirstOrDefaultAsync(ec => ec.Id == examCaseId, cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{examCaseId}'.");
        }

        var editableResult = examCase.EnsureEditableForClinicalExam();
        if (editableResult.IsFailure)
        {
            return editableResult;
        }

        var previousVersion = examCase.RowVersion;
        if (examCase.Status == ExamCaseStatuses.Amended)
        {
            examCase.MarkAmendmentChanged();
        }
        else
        {
            var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCaseId, cancellationToken);
            examCase.SyncClinicalReadiness(
                examCase.VitalSign is not null,
                examCase.Stations,
                orders.Select(o => (o.IsRequired, o.Status)).ToList());
        }

        if (examCase.RowVersion != previousVersion)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    private static ExamCaseClinicalSnapshotDto ToSnapshot(ExamCase examCase) =>
        new(
            examCase.Id,
            examCase.CaseCode,
            examCase.PatientId,
            examCase.Patient.FullName,
            examCase.Patient.CitizenId,
            examCase.Patient.DateOfBirth,
            examCase.Patient.Gender,
            examCase.Patient.PhoneNumber,
            examCase.ExamMode,
            examCase.PurposeType,
            examCase.Status,
            examCase.AmendmentHasChanges,
            examCase.RegisteredAt);
}
