using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EfUserAccountRepository(IamDbContext dbContext) : IUserAccountRepository
{
    public async Task<IReadOnlyList<UserAccount>> ListAsync(
        string? role,
        bool? activeOnly,
        string? search,
        CancellationToken cancellationToken = default)
    {
        IQueryable<UserAccount> query = dbContext.UserAccounts
            .AsNoTracking()
            .Include(u => u.Practitioner);

        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalizedRole = role.Trim().ToUpperInvariant();
            query = query.Where(u => u.Roles.Contains(normalizedRole));
        }

        if (activeOnly == true)
        {
            query = query.Where(u => u.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.Username, pattern) ||
                EF.Functions.ILike(u.FullName, pattern) ||
                (u.Email != null && EF.Functions.ILike(u.Email, pattern)));
        }

        return await query
            .OrderBy(u => u.Username)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserAccount?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserAccounts
            .Include(u => u.Practitioner)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserAccounts
            .AsNoTracking()
            .AnyAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserAccounts
            .AsNoTracking()
            .AnyAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserAccounts
            .AsNoTracking()
            .AnyAsync(u => u.Email == email, cancellationToken);
    }

    public void Add(UserAccount user)
    {
        dbContext.UserAccounts.Add(user);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
