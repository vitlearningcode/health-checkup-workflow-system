using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Domain.Repositories;

public interface IUserAccountRepository
{
    Task<IReadOnlyList<UserAccount>> ListAsync(
        string? role,
        bool? activeOnly,
        string? search,
        CancellationToken cancellationToken = default);

    Task<UserAccount?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    void Add(UserAccount user);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
