using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Users.ListUsers;

public sealed record ListUsersQuery(
    string? Role = null,
    bool? ActiveOnly = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<UserAccountDto>>>;
