using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Users.ListUsers;

internal sealed class ListUsersQueryHandler(IUserAccountRepository userRepository)
    : IRequestHandler<ListUsersQuery, Result<IReadOnlyList<UserAccountDto>>>
{
    public async Task<Result<IReadOnlyList<UserAccountDto>>> Handle(
        ListUsersQuery request,
        CancellationToken cancellationToken)
    {
        var users = await userRepository.ListAsync(
            request.Role,
            request.ActiveOnly,
            request.Search,
            cancellationToken);

        IReadOnlyList<UserAccountDto> dtos = users
            .Select(UserAccountDto.FromEntity)
            .ToList();

        return Result.Success(dtos);
    }
}
