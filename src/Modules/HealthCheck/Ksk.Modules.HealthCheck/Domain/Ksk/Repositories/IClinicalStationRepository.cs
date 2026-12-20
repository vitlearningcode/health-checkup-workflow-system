using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public interface IClinicalStationRepository
{
    Task<IReadOnlyList<StationExecution>> ListQueueStationsAsync(
        IReadOnlyCollection<Guid>? authorizedSpecialtyIds,
        Guid? specialtyId,
        string? stationStatus,
        string? search,
        CancellationToken cancellationToken = default);

    Task<ExamCase?> GetCaseWithStationsAndObservationsAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(
        Guid templateVersionId,
        IReadOnlyCollection<Guid> specialtyIds,
        string patientGender,
        CancellationToken cancellationToken = default);

    void AddObservation(ClinicalObservation observation);

    void RemoveObservations(IEnumerable<ClinicalObservation> observations);

    void AddStation(StationExecution station);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
