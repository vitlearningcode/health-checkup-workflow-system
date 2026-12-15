using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;

public interface IServicePackageRepository
{
    Task<IReadOnlyList<ServicePackage>> ListWithDetailsAsync(
        string? purposeType,
        string? gender,
        bool? activeOnly,
        CancellationToken cancellationToken = default);

    Task<ServicePackage?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string packageCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<ServicePackageItem?> GetItemByIdAsync(
        Guid servicePackageId,
        Guid itemId,
        CancellationToken cancellationToken = default);

    Task<bool> HasSpecialtyItemAsync(
        Guid servicePackageId,
        Guid specialtyId,
        CancellationToken cancellationToken = default);

    Task<bool> HasDiagnosticServiceItemAsync(
        Guid servicePackageId,
        Guid diagnosticServiceId,
        CancellationToken cancellationToken = default);

    void Add(ServicePackage servicePackage);

    void AddItem(ServicePackageItem item);

    void RemoveItem(ServicePackageItem item);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
