using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EfIamAuthRepository(IamDbContext dbContext) : IIamAuthRepository
{
    public async Task<UserAccount?> GetUserWithPractitionerByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        return await QueryUsersWithPractitioner()
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<UserAccount?> GetUserWithPractitionerByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await QueryUsersWithPractitioner()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<Practitioner?> GetPractitionerWithSpecialtiesByUserIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .Include(p => p.PractitionerSpecialties)
                .ThenInclude(ps => ps.Specialty)
            .FirstOrDefaultAsync(p => p.UserAccountId == userAccountId, cancellationToken);
    }

    public async Task<Practitioner?> GetPractitionerByIdAsync(
        Guid practitionerId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == practitionerId, cancellationToken);
    }

    public async Task<Specialty?> GetSpecialtyByIdAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == specialtyId, cancellationToken);
    }

    public async Task<IReadOnlyList<Specialty>> GetActiveLeafSpecialtiesByParentIdsAsync(
        IReadOnlyCollection<Guid> parentSpecialtyIds,
        CancellationToken cancellationToken = default)
    {
        if (parentSpecialtyIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Specialties
            .AsNoTracking()
            .Where(s =>
                s.IsActive &&
                s.IsLeaf &&
                s.ParentSpecialtyId.HasValue &&
                parentSpecialtyIds.Contains(s.ParentSpecialtyId.Value))
            .OrderBy(s => s.DisplayOrder)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<UserAccount> QueryUsersWithPractitioner()
    {
        return dbContext.UserAccounts
            .AsNoTracking()
            .Include(u => u.Practitioner!)
                .ThenInclude(p => p.PractitionerSpecialties)
                    .ThenInclude(ps => ps.Specialty);
    }
}
