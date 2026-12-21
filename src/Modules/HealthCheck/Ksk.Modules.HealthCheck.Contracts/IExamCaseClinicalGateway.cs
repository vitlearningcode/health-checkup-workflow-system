using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Contracts;

/// <summary>
/// Cross-module gateway allowing <c>Ksk.Modules.Diagnostics</c> to validate exam case state,
/// resolve patient gender/metadata, and trigger <c>READY_FOR_CONCLUSION -> IN_PROGRESS</c> rollbacks
/// or <c>AMENDED</c> dirty tracking with zero cross-schema foreign keys.
/// </summary>
public interface IExamCaseClinicalGateway
{
    Task<ExamCaseClinicalSnapshotDto?> GetCaseSnapshotAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>> GetCasesByIdsAsync(
        IReadOnlyCollection<Guid> examCaseIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>> GetActiveQueueCasesAsync(
        string? search,
        CancellationToken cancellationToken = default);

    Task<Result<ExamCaseClinicalSnapshotDto>> ValidateCaseForClinicalActionAsync(
        Guid examCaseId,
        Guid? orderedFromStationId = null,
        CancellationToken cancellationToken = default);

    Task<Result> NotifySupplementalDiagnosticOrderedAsync(
        Guid examCaseId,
        bool isRequired,
        CancellationToken cancellationToken = default);

    Task<Result> NotifyDiagnosticOrderUpdatedAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);
}
