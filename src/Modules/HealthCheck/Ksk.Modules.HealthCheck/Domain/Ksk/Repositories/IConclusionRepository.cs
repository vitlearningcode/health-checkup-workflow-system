using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public sealed record ConclusionQueueFilter(
    IReadOnlyCollection<string> Statuses,
    string? PurposeType = null,
    Guid? CorporateContractId = null,
    string? Search = null);

public interface IConclusionRepository
{
    Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(
        ConclusionQueueFilter filter,
        CancellationToken cancellationToken = default);

    Task<ExamCase?> GetCaseForConclusionAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(
        Guid templateVersionId,
        string? patientGender,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<ClinicalParameterDef>>> GetTemplateParametersByTemplateIdsAsync(
        IReadOnlyCollection<Guid> templateVersionIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> ListAuditLogsByEntityIdsAsync(
        IReadOnlyCollection<Guid> entityIds,
        CancellationToken cancellationToken = default);

    Task<bool> PatientExistsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    Task SupersedeAndInsertConclusionAsync(
        ConclusionVersion? previousCurrentVersion,
        ConclusionVersion newVersion,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
