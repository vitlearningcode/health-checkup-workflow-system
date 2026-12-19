using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfExamCaseBillingGateway(
    HealthCheckDbContext dbContext,
    IDiagnosticOrderGateway diagnosticOrderGateway) : IExamCaseBillingGateway
{
    public async Task<IReadOnlyList<PendingBillingCaseDto>> ListPendingGatekeepingCasesAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ExamCases
            .AsNoTracking()
            .Include(ec => ec.Patient)
            .Include(ec => ec.ServicePackage)
            .Include(ec => ec.Stations)
            .Where(ec =>
                ec.ExamMode == ExamModes.Individual &&
                ec.Status == ExamCaseStatuses.Registered &&
                ec.BillingStatus == CaseBillingStatuses.Unpaid);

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

        if (cases.Count == 0)
        {
            return [];
        }

        var diagMap = await diagnosticOrderGateway.GetByExamCaseIdsAsync(
            cases.Select(c => c.Id).ToArray(),
            cancellationToken);

        return cases.Select(ec =>
        {
            var extraStations = ec.Stations
                .Where(s => s.OrderSource != StationOrderSources.PackageMandatory)
                .Sum(s => s.PriceSnapshot);

            var orders = diagMap.TryGetValue(ec.Id, out var list) ? list : [];
            var extraDiagnostics = orders
                .Where(o => o.OrderSource != StationOrderSources.PackageMandatory &&
                            o.Status != "CANCELLED")
                .Sum(o => o.PriceSnapshot);

            var total = ec.PackagePriceSnapshot + extraStations + extraDiagnostics;

            return new PendingBillingCaseDto(
                ec.Id,
                ec.CaseCode,
                ec.PatientId,
                ec.Patient.FullName,
                ec.Patient.CitizenId,
                ec.Patient.DateOfBirth,
                ec.Patient.Gender,
                ec.Patient.PhoneNumber,
                ec.PurposeType,
                ec.ServicePackageId,
                ec.ServicePackage?.PackageName,
                ec.PackagePriceSnapshot,
                extraStations,
                extraDiagnostics,
                total,
                ec.RegisteredAt);
        }).ToList();
    }

    public async Task<ExamCaseBillingSnapshotDto?> GetCaseBillingSnapshotAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var ec = await dbContext.ExamCases
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.Stations)
            .FirstOrDefaultAsync(x => x.Id == examCaseId, cancellationToken);

        if (ec is null)
        {
            return null;
        }

        var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(ec.Id, cancellationToken);
        var extraStations = ec.Stations
            .Where(s => s.OrderSource != StationOrderSources.PackageMandatory)
            .Sum(s => s.PriceSnapshot);
        var extraDiagnostics = orders
            .Where(o => o.OrderSource != StationOrderSources.PackageMandatory &&
                        o.Status != "CANCELLED")
            .Sum(o => o.PriceSnapshot);

        return new ExamCaseBillingSnapshotDto(
            ec.Id,
            ec.CaseCode,
            ec.PatientId,
            ec.Patient.FullName,
            ec.Patient.CitizenId,
            ec.ExamMode,
            ec.PurposeType,
            ec.Status,
            ec.BillingStatus,
            ec.PackagePriceSnapshot,
            extraStations,
            extraDiagnostics,
            ec.PackagePriceSnapshot + extraStations + extraDiagnostics);
    }

    public async Task<Result> UnlockCaseAfterPaymentAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var examCase = await dbContext.ExamCases
            .FirstOrDefaultAsync(x => x.Id == examCaseId, cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{examCaseId}'.");
        }

        var unlockResult = examCase.UnlockAfterGatekeepingPayment();
        if (unlockResult.IsFailure)
        {
            return unlockResult;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
