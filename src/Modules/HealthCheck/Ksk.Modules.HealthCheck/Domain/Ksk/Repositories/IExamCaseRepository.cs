using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public sealed record ExamCaseListFilter(
    string? Status = null,
    string? ExamMode = null,
    string? PurposeType = null,
    string? BillingStatus = null,
    Guid? CorporateContractId = null,
    string? Search = null);

public interface IExamCaseRepository
{
    Task<IReadOnlyList<ExamCase>> ListAsync(
        ExamCaseListFilter filter,
        CancellationToken cancellationToken = default);

    Task<ExamCase?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> HasOpenCaseForPurposeAsync(
        Guid patientId,
        string purposeType,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveCaseInContractAsync(
        Guid corporateContractId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>> GetActiveCitizenIdsInContractAsync(
        Guid corporateContractId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetPatientIdsWithOpenCaseForPurposeAsync(
        IReadOnlyCollection<Guid> patientIds,
        string purposeType,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GenerateNextCaseCodesAsync(
        int year,
        int count,
        CancellationToken cancellationToken = default);

    void Add(ExamCase examCase);

    void AddStations(IEnumerable<StationExecution> stations);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
