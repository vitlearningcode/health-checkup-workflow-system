using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Auth.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<Result<CurrentUserResponse>>;
