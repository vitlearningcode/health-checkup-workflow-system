using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Users.CreateUser;

public sealed record CreateUserCommand(
    string Username,
    string Password,
    string FullName,
    string? Email,
    IReadOnlyList<string> Roles,
    bool IsActive = true) : IRequest<Result<UserAccountDto>>;
