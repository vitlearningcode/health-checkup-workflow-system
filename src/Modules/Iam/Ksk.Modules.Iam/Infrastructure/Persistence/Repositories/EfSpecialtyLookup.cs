using Ksk.Modules.Iam.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EfSpecialtyLookup(IamDbContext dbContext) : ISpecialtyLookup
{
    public async Task<SpecialtyLookupDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SpecialtyLookupDto(
                s.Id,
                s.ParentSpecialtyId,
                s.Code,
                s.Name,
                s.IsLeaf,
                s.DefaultPrice,
                s.IsActive,
                s.DisplayOrder))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, SpecialtyLookupDto>();
        }

        var distinctIds = ids.Distinct().ToArray();
        var items = await dbContext.Specialties
            .AsNoTracking()
            .Where(s => distinctIds.Contains(s.Id))
            .Select(s => new SpecialtyLookupDto(
                s.Id,
                s.ParentSpecialtyId,
                s.Code,
                s.Name,
                s.IsLeaf,
                s.DefaultPrice,
                s.IsActive,
                s.DisplayOrder))
            .ToListAsync(cancellationToken);

        return items.ToDictionary(s => s.Id);
    }

    public async Task<bool> IsLeafActiveAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .AsNoTracking()
            .AnyAsync(s => s.Id == id && s.IsLeaf && s.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Specialties
            .AsNoTracking()
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Code)
            .Select(s => new SpecialtyLookupDto(
                s.Id,
                s.ParentSpecialtyId,
                s.Code,
                s.Name,
                s.IsLeaf,
                s.DefaultPrice,
                s.IsActive,
                s.DisplayOrder))
            .ToListAsync(cancellationToken);
    }
}
