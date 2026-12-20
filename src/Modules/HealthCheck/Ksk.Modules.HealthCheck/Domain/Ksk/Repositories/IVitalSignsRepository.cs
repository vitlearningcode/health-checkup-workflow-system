using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public interface IVitalSignsRepository
{
    Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(
        bool? measuredOnly,
        bool? pendingOnly,
        string? search,
        CancellationToken cancellationToken = default);

    Task<ExamCase?> GetCaseWithVitalsAndStationsAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    void AddVitalSign(VitalSign vitalSign);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
