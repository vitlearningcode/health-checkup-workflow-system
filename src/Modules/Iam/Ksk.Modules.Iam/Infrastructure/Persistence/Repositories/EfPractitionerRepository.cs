using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EfPractitionerRepository(IamDbContext dbContext) : IPractitionerRepository
{
    public async Task<IReadOnlyList<Practitioner>> ListAsync(
        bool? activeOnly,
        bool? canConcludeKsk,
        string? search,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Practitioner> query = dbContext.Practitioners
            .AsNoTracking()
            .Include(p => p.UserAccount)
            .Include(p => p.PractitionerSpecialties)
                .ThenInclude(ps => ps.Specialty);

        if (activeOnly == true)
        {
            query = query.Where(p => p.IsActive);
        }

        if (canConcludeKsk.HasValue)
        {
            query = query.Where(p => p.CanConcludeKsk == canConcludeKsk.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.PractitionerCode, pattern) ||
                EF.Functions.ILike(p.FullName, pattern) ||
                EF.Functions.ILike(p.LicenseNumber, pattern));
        }

        return await query
            .OrderBy(p => p.PractitionerCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<Practitioner?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .Include(p => p.UserAccount)
            .Include(p => p.PractitionerSpecialties)
                .ThenInclude(ps => ps.Specialty)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .AnyAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string practitionerCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .AnyAsync(
                p => p.PractitionerCode == practitionerCode && (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<bool> ExistsByLicenseNumberAsync(
        string licenseNumber,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .AnyAsync(
                p => p.LicenseNumber == licenseNumber && (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<bool> ExistsByUserAccountIdAsync(
        Guid userAccountId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .AnyAsync(
                p => p.UserAccountId == userAccountId && (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<IReadOnlyList<PractitionerSpecialty>> ListAssignmentsAsync(
        Guid practitionerId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PractitionerSpecialties
            .AsNoTracking()
            .Include(ps => ps.Specialty)
            .Where(ps => ps.PractitionerId == practitionerId)
            .OrderBy(ps => ps.Specialty.DisplayOrder)
            .ThenByDescending(ps => ps.EffectiveFrom)
            .ToListAsync(cancellationToken);
    }

    public async Task<PractitionerSpecialty?> GetAssignmentAsync(
        Guid practitionerId,
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PractitionerSpecialties
            .Include(ps => ps.Specialty)
            .FirstOrDefaultAsync(
                ps => ps.Id == assignmentId && ps.PractitionerId == practitionerId,
                cancellationToken);
    }

    public async Task<bool> AssignmentPeriodExistsAsync(
        Guid practitionerId,
        Guid specialtyId,
        DateOnly effectiveFrom,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PractitionerSpecialties
            .AsNoTracking()
            .AnyAsync(
                ps => ps.PractitionerId == practitionerId &&
                      ps.SpecialtyId == specialtyId &&
                      ps.EffectiveFrom == effectiveFrom,
                cancellationToken);
    }

    public void Add(Practitioner practitioner)
    {
        dbContext.Practitioners.Add(practitioner);
    }

    public void AddAssignment(PractitionerSpecialty assignment)
    {
        dbContext.PractitionerSpecialties.Add(assignment);
    }

    public void RemoveAssignment(PractitionerSpecialty assignment)
    {
        dbContext.PractitionerSpecialties.Remove(assignment);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
