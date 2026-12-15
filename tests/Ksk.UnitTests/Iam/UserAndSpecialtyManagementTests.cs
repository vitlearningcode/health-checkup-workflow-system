using Ksk.Modules.Iam.Application.Specialties.ListSpecialties;
using Ksk.Modules.Iam.Application.Specialties.UpdateSpecialty;
using Ksk.Modules.Iam.Application.Users.UpdateUserStatus;
using Ksk.Modules.Iam.Contracts;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Iam;

public sealed class UserAndSpecialtyManagementTests
{
    private static readonly Guid AdminUserId = Guid.Parse("00000001-0000-4000-8000-000000000001");
    private static readonly Guid ReceptionistUserId = Guid.Parse("00000001-0000-4000-8000-000000000002");
    private static readonly Guid NoiParentId = Guid.Parse("00000003-0000-4000-8000-000000000001");

    [Fact]
    public async Task UpdateUserStatus_ShouldBlockLoggedInAdminFromDeactivatingSelf_AndAllowDeactivatingAnotherUser()
    {
        var userRepository = new InMemoryUserAccountRepository();
        var currentUser = new FakeCurrentUser(AdminUserId, "admin", [KskRoles.Admin]);
        var handler = new UpdateUserStatusCommandHandler(userRepository, currentUser);

        var selfLockResult = await handler.Handle(
            new UpdateUserStatusCommand(AdminUserId, IsActive: false),
            CancellationToken.None);

        Assert.True(selfLockResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, selfLockResult.Error.Type);
        Assert.Equal("Iam.CannotDeactivateSelf", selfLockResult.Error.Code);

        var otherLockResult = await handler.Handle(
            new UpdateUserStatusCommand(ReceptionistUserId, IsActive: false),
            CancellationToken.None);

        Assert.True(otherLockResult.IsSuccess);
        Assert.False(otherLockResult.Value.IsActive);
    }

    [Fact]
    public async Task UpdateSpecialty_ShouldBlockConvertingParentNoiToLeaf_WhileChildSpecialtiesExist()
    {
        var specialtyRepository = new InMemorySpecialtyRepository();
        var handler = new UpdateSpecialtyCommandHandler(specialtyRepository);

        var result = await handler.Handle(
            new UpdateSpecialtyCommand(
                NoiParentId,
                ParentSpecialtyId: null,
                Code: "NOI",
                Name: "Nội khoa",
                IsLeaf: true,
                DefaultPrice: 50000m,
                DisplayOrder: 1,
                IsActive: true),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
        Assert.Equal("Iam.SpecialtyHasChildren", result.Error.Code);
    }

    [Fact]
    public async Task ListSpecialties_WithTreeTrue_ShouldBuildTwoLevelHierarchyForNoiAndEightChildren()
    {
        var specialtyRepository = new InMemorySpecialtyRepository();
        var handler = new ListSpecialtiesQueryHandler(specialtyRepository);

        var result = await handler.Handle(
            new ListSpecialtiesQuery(Tree: true, OnlyLeaf: false, ActiveOnly: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var noiRoot = Assert.Single(result.Value, s => s.Code == "NOI");
        Assert.False(noiRoot.IsLeaf);
        Assert.Equal(8, noiRoot.Children.Count);
    }

    private sealed class FakeCurrentUser(Guid userId, string username, IReadOnlyList<string> roles) : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public Guid? UserId => userId;

        public string? Username => username;

        public IReadOnlyList<string> Roles => roles;

        public string? IpAddress => "127.0.0.1";

        public string? TraceId => "test-trace-001";

        public bool IsInRole(string role) => roles.Contains(role, StringComparer.Ordinal);
    }

    private sealed class InMemoryUserAccountRepository : IUserAccountRepository
    {
        private readonly Dictionary<Guid, UserAccount> _users = new()
        {
            [AdminUserId] = new UserAccount
            {
                Id = AdminUserId,
                Username = "admin",
                PasswordHash = "hash",
                FullName = "Quản trị viên",
                Roles = [KskRoles.Admin],
                IsActive = true
            },
            [ReceptionistUserId] = new UserAccount
            {
                Id = ReceptionistUserId,
                Username = "letan01",
                PasswordHash = "hash",
                FullName = "Lễ tân 01",
                Roles = [KskRoles.Receptionist],
                IsActive = true
            }
        };

        public Task<IReadOnlyList<UserAccount>> ListAsync(string? role, bool? activeOnly, string? search, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UserAccount>>(_users.Values.ToList());

        public Task<UserAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.GetValueOrDefault(id));

        public Task<bool> ExistsByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.ContainsKey(id));

        public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.Values.Any(u => u.Username == username));

        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.Values.Any(u => u.Email == email));

        public void Add(UserAccount user) => _users[user.Id] = user;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemorySpecialtyRepository : ISpecialtyRepository
    {
        private readonly List<Specialty> _specialties;

        public InMemorySpecialtyRepository()
        {
            _specialties =
            [
                new Specialty
                {
                    Id = NoiParentId,
                    ParentSpecialtyId = null,
                    Code = "NOI",
                    Name = "Nội khoa (Nhóm cha)",
                    IsLeaf = false,
                    DefaultPrice = 0m,
                    DisplayOrder = 1,
                    IsActive = true
                }
            ];

            for (short i = 1; i <= 8; i++)
            {
                _specialties.Add(new Specialty
                {
                    Id = Guid.NewGuid(),
                    ParentSpecialtyId = NoiParentId,
                    Code = $"NOI_CHILD_{i}",
                    Name = $"Mục con {i}",
                    IsLeaf = true,
                    DefaultPrice = 50000m,
                    DisplayOrder = (short)(i + 1),
                    IsActive = true
                });
            }

            _specialties.Add(new Specialty
            {
                Id = Guid.NewGuid(),
                ParentSpecialtyId = null,
                Code = "NGOAI",
                Name = "Ngoại khoa",
                IsLeaf = true,
                DefaultPrice = 60000m,
                DisplayOrder = 10,
                IsActive = true
            });
        }

        public Task<IReadOnlyList<Specialty>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Specialty> list = _specialties
                .Where(s => !activeOnly || s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .ToList();
            return Task.FromResult(list);
        }

        public Task<Specialty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_specialties.FirstOrDefault(s => s.Id == id));

        public Task<bool> ExistsByCodeAsync(string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_specialties.Any(s => s.Code == code && (!excludeId.HasValue || s.Id != excludeId.Value)));

        public Task<bool> HasChildrenAsync(Guid specialtyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_specialties.Any(s => s.ParentSpecialtyId == specialtyId));

        public void Add(Specialty specialty) => _specialties.Add(specialty);

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
