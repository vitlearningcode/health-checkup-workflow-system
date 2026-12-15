using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Auth.Login;

public sealed record LoginCommand(string Username, string Password) : IRequest<Result<LoginResponse>>;
