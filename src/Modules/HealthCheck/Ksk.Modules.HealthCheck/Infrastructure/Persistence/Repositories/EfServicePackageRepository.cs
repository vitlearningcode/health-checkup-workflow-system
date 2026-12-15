using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfServicePackageRepository(HealthCheckDbContext dbContext) : IServicePackageRepository
{
    public async Task<IReadOnlyList<ServicePackage>> ListWithDetailsAsync(
        string? purposeType,
        string? gender,
        bool? activeOnly,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ServicePackage> query = dbContext.ServicePackages
            .AsNoTracking()
            .Include(sp => sp.TemplateVersion)
            .Include(sp => sp.Items);

        if (!string.IsNullOrWhiteSpace(purposeType))
        {
            var normalizedPurpose = purposeType.Trim().ToUpperInvariant();
            query = query.Where(sp => sp.PurposeType == normalizedPurpose);
        }

        if (!string.IsNullOrWhiteSpace(gender))
        {
            var normalizedGender = gender.Trim().ToUpperInvariant();
            query = normalizedGender switch
            {
                ApplicableGenders.Male => query.Where(sp =>
                    sp.ApplicableGender == ApplicableGenders.All || sp.ApplicableGender == ApplicableGenders.Male),
                ApplicableGenders.Female => query.Where(sp =>
                    sp.ApplicableGender == ApplicableGenders.All || sp.ApplicableGender == ApplicableGenders.Female),
                ApplicableGenders.All => query.Where(sp => sp.ApplicableGender == ApplicableGenders.All),
                _ => query.Where(sp => sp.ApplicableGender == normalizedGender)
            };
        }

        if (activeOnly == true)
        {
            query = query.Where(sp => sp.IsActive);
        }

        return await query
            .OrderBy(sp => sp.PackageCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<ServicePackage?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ServicePackages
            .Include(sp => sp.TemplateVersion)
            .Include(sp => sp.Items)
            .FirstOrDefaultAsync(sp => sp.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string packageCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ServicePackages
            .AsNoTracking()
            .AnyAsync(
                sp => sp.PackageCode == packageCode && (!excludeId.HasValue || sp.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<ServicePackageItem?> GetItemByIdAsync(
        Guid servicePackageId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ServicePackageItems
            .FirstOrDefaultAsync(
                i => i.Id == itemId && i.ServicePackageId == servicePackageId,
                cancellationToken);
    }

    public async Task<bool> HasSpecialtyItemAsync(
        Guid servicePackageId,
        Guid specialtyId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ServicePackageItems
            .AsNoTracking()
            .AnyAsync(
                i => i.ServicePackageId == servicePackageId && i.SpecialtyId == specialtyId,
                cancellationToken);
    }

    public async Task<bool> HasDiagnosticServiceItemAsync(
        Guid servicePackageId,
        Guid diagnosticServiceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ServicePackageItems
            .AsNoTracking()
            .AnyAsync(
                i => i.ServicePackageId == servicePackageId && i.DiagnosticServiceId == diagnosticServiceId,
                cancellationToken);
    }

    public void Add(ServicePackage servicePackage)
    {
        dbContext.ServicePackages.Add(servicePackage);
    }

    public void AddItem(ServicePackageItem item)
    {
        dbContext.ServicePackageItems.Add(item);
    }

    public void RemoveItem(ServicePackageItem item)
    {
        dbContext.ServicePackageItems.Remove(item);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
