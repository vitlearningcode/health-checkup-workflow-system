using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;

internal sealed class EfPatientRepository(HealthCheckDbContext dbContext) : IPatientRepository
{
    public async Task<IReadOnlyList<Patient>> SearchAsync(
        string? search,
        string? citizenId,
        string? fullName,
        string? phoneNumber,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Patient> query = dbContext.Patients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(citizenId))
        {
            var term = citizenId.Trim();
            query = query.Where(p => EF.Functions.ILike(p.CitizenId, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var term = fullName.Trim();
            query = query.Where(p => EF.Functions.ILike(p.FullName, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            var term = phoneNumber.Trim();
            query = query.Where(p => p.PhoneNumber != null && EF.Functions.ILike(p.PhoneNumber, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                EF.Functions.ILike(p.CitizenId, $"%{term}%") ||
                EF.Functions.ILike(p.FullName, $"%{term}%") ||
                (p.PhoneNumber != null && EF.Functions.ILike(p.PhoneNumber, $"%{term}%")));
        }

        return await query
            .OrderByDescending(p => p.UpdatedAt)
            .ThenBy(p => p.FullName)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Patient?> GetByIdentityAsync(
        string citizenIdType,
        string nationalityCode,
        string citizenId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Patients.FirstOrDefaultAsync(
            p => p.CitizenIdType == citizenIdType &&
                 p.NationalityCode == nationalityCode &&
                 p.CitizenId == citizenId,
            cancellationToken);

    public async Task<bool> ExistsByIdentityAsync(
        string citizenIdType,
        string nationalityCode,
        string citizenId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default) =>
        await dbContext.Patients
            .AsNoTracking()
            .AnyAsync(
                p => p.CitizenIdType == citizenIdType &&
                     p.NationalityCode == nationalityCode &&
                     p.CitizenId == citizenId &&
                     (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);

    public void Add(Patient patient) => dbContext.Patients.Add(patient);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
