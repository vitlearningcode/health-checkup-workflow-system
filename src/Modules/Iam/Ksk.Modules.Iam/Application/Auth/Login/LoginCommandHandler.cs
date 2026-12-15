using Ksk.Modules.Iam.Application.Abstractions;
using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Auth.Login;

internal sealed class LoginCommandHandler(
    IIamAuthRepository iamRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    AuthProfileMapper profileMapper)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedUsername = request.Username.Trim();
        var user = await iamRepository.GetUserWithPractitionerByUsernameAsync(
            normalizedUsername,
            cancellationToken);

        if (user is null || !passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            return Error.Unauthorized(
                "Iam.InvalidCredentials",
                "Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        if (!user.IsActive)
        {
            return Error.Forbidden(
                "Iam.UserInactive",
                "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");
        }

        var token = jwtTokenGenerator.GenerateToken(user);
        var profile = await profileMapper.MapAsync(user, cancellationToken);

        return new LoginResponse(
            token.AccessToken,
            "Bearer",
            token.ExpiresAt,
            profile);
    }
}
