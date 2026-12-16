using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Users.UpdateUserStatus;

public sealed record UpdateUserStatusCommand(
    Guid UserId,
    bool IsActive) : IRequest<Result<UserAccountDto>>;
