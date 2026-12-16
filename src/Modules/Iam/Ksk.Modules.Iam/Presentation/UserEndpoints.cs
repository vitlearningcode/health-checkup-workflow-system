using Ksk.Modules.Iam.Application.Users.CreateUser;
using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.Modules.Iam.Application.Users.ListUsers;
using Ksk.Modules.Iam.Application.Users.UpdateUserStatus;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Iam.Presentation;

public sealed record CreateUserRequest(
    string Username,
    string Password,
    string FullName,
    string? Email,
    IReadOnlyList<string> Roles,
    bool IsActive = true);

public sealed record UpdateUserStatusRequest(bool IsActive);

internal static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users")
            .WithTags("IAM — User Accounts")
            .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin));

        group.MapGet("/", async (
            [FromQuery] string? role,
            [FromQuery] bool? activeOnly,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListUsersQuery(role, activeOnly, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("ListUsers")
        .WithSummary("Danh sách tài khoản người dùng (chỉ ADMIN)")
        .Produces<IReadOnlyList<UserAccountDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", async (
            [FromBody] CreateUserRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateUserCommand(
                    request.Username,
                    request.Password,
                    request.FullName,
                    request.Email,
                    request.Roles,
                    request.IsActive),
                cancellationToken);

            return result.ToCreatedHttpResult(u => $"/api/v1/users/{u.Id}", httpContext);
        })
        .WithName("CreateUser")
        .WithSummary("Tạo tài khoản người dùng mới với băm mật khẩu Argon2id (chỉ ADMIN)")
        .Produces<UserAccountDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id:guid}/status", async (
            Guid id,
            [FromBody] UpdateUserStatusRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateUserStatusCommand(id, request.IsActive),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("UpdateUserStatus")
        .WithSummary("Bật/tắt trạng thái hoạt động của tài khoản, chặn tự khóa tài khoản đang đăng nhập (chỉ ADMIN)")
        .Produces<UserAccountDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
