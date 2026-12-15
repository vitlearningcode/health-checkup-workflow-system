using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Auth.GetCurrentUser;

internal sealed class GetCurrentUserQueryHandler(
    ICurrentUser currentUser,
    IIamAuthRepository iamRepository,
    AuthProfileMapper profileMapper)
    : IRequestHandler<GetCurrentUserQuery, Result<CurrentUserResponse>>
{
    public async Task<Result<CurrentUserResponse>> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return Error.Unauthorized(
                "Iam.Unauthenticated",
                "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.");
        }

        var user = await iamRepository.GetUserWithPractitionerByIdAsync(
            currentUser.UserId.Value,
            cancellationToken);

        if (user is null)
        {
            return Error.Unauthorized(
                "Iam.UserNotFound",
                "Tài khoản không còn tồn tại trong hệ thống.");
        }

        if (!user.IsActive)
        {
            return Error.Forbidden(
                "Iam.UserInactive",
                "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");
        }

        return await profileMapper.MapAsync(user, cancellationToken);
    }
}
