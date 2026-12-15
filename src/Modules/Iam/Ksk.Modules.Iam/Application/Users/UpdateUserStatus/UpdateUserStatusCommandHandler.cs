using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Users.UpdateUserStatus;

internal sealed class UpdateUserStatusCommandHandler(
    IUserAccountRepository userRepository,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateUserStatusCommand, Result<UserAccountDto>>
{
    public async Task<Result<UserAccountDto>> Handle(
        UpdateUserStatusCommand request,
        CancellationToken cancellationToken)
    {
        if (!request.IsActive &&
            currentUser.UserId.HasValue &&
            currentUser.UserId.Value == request.UserId)
        {
            return Error.Unprocessable(
                "Iam.CannotDeactivateSelf",
                "Không thể tự khóa tài khoản quản trị đang đăng nhập.");
        }

        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound(
                "Iam.UserNotFound",
                "Không tìm thấy tài khoản người dùng.");
        }

        user.IsActive = request.IsActive;
        await userRepository.SaveChangesAsync(cancellationToken);

        return UserAccountDto.FromEntity(user);
    }
}
