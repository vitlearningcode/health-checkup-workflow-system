using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions;

internal static class ConclusionAuthorizationHelper
{
    public static async Task<Result<AuthorizedPractitionerDto>> AuthorizeConcludingPractitionerAsync(
        ICurrentUser currentUser,
        IPractitionerAuthorizer practitionerAuthorizer,
        Guid? requestedPractitionerId,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        if (requestedPractitionerId.HasValue)
        {
            if (currentUser.IsInRole(KskRoles.Admin))
            {
                var adminSelected = await practitionerAuthorizer.AuthorizePractitionerByIdAsync(
                    requestedPractitionerId.Value,
                    cancellationToken);

                if (adminSelected.IsFailure)
                {
                    return adminSelected;
                }

                if (!adminSelected.Value.CanConcludeKsk)
                {
                    return Error.Forbidden(
                        "Iam.CannotConcludeKsk",
                        $"Nhân sự ({adminSelected.Value.FullName}) không có thẩm quyền ký kết luận hồ sơ khám sức khỏe (can_conclude_ksk = false).");
                }

                return adminSelected;
            }

            var ownResult = await practitionerAuthorizer.AuthorizeConclusionAsync(actorUserId.Value, cancellationToken);
            if (ownResult.IsFailure)
            {
                return ownResult;
            }

            if (ownResult.Value.PractitionerId != requestedPractitionerId.Value)
            {
                return Error.Forbidden(
                    "Conclusion.PractitionerMismatch",
                    "Không thể ký kết luận dưới tên nhân sự y tế khác với tài khoản đang đăng nhập.");
            }

            return ownResult;
        }

        return await practitionerAuthorizer.AuthorizeConclusionAsync(actorUserId.Value, cancellationToken);
    }
}
