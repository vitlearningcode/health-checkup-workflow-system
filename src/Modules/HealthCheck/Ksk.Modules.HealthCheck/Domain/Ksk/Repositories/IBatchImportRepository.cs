using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;

public interface IBatchImportRepository
{
    Task<BatchImportJob?> GetByIdWithDetailsAsync(
        Guid batchId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsActiveByHashAsync(
        Guid corporateContractId,
        string fileHashSha256,
        CancellationToken cancellationToken = default);

    void AddJob(BatchImportJob job);

    void AddRows(IEnumerable<BatchImportRow> rows);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
