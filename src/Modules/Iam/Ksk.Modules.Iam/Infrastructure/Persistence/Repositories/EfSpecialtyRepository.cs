using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EfSpecialtyRepository(IamDbContext dbContext) : ISpecialtyRepository
{
    public async Task<IReadOnlyList<Specialty>> ListAsync(
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Specialty> query = dbContext.Specialties.AsNoTracking();

        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<Specialty?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .AsNoTracking()
            .AnyAsync(
                s => s.Code == code && (!excludeId.HasValue || s.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<bool> HasChildrenAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .AsNoTracking()
            .AnyAsync(s => s.ParentSpecialtyId == specialtyId, cancellationToken);
    }

    public void Add(Specialty specialty)
    {
        dbContext.Specialties.Add(specialty);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
