using Ksk.Modules.Iam.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EfPractitionerLookup(IamDbContext dbContext) : IPractitionerLookup
{
    public async Task<PractitionerLookupDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Practitioners
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PractitionerLookupDto(
                p.Id,
                p.PractitionerCode,
                p.FullName,
                p.ProfessionalTitle,
                p.LicenseNumber))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, PractitionerLookupDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, PractitionerLookupDto>();
        }

        var distinctIds = ids.Distinct().ToArray();
        var items = await dbContext.Practitioners
            .AsNoTracking()
            .Where(p => distinctIds.Contains(p.Id))
            .Select(p => new PractitionerLookupDto(
                p.Id,
                p.PractitionerCode,
                p.FullName,
                p.ProfessionalTitle,
                p.LicenseNumber))
            .ToListAsync(cancellationToken);

        return items.ToDictionary(p => p.Id);
    }
}
