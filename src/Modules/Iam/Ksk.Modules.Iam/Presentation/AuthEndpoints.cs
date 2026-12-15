using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.Modules.Iam.Application.Auth.GetCurrentUser;
using Ksk.Modules.Iam.Application.Auth.Login;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Iam.Presentation;

public sealed record LoginRequest(string Username, string Password);

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth")
            .WithTags("IAM & Authentication");

        group.MapPost("/login", async (
            [FromBody] LoginRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new LoginCommand(request.Username, request.Password),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .AllowAnonymous()
        .WithName("Login")
        .WithSummary("Đăng nhập hệ thống KSK (Argon2id + JWT)")
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/me", async (
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCurrentUserQuery(), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("GetCurrentUser")
        .WithSummary("Lấy thông tin tài khoản, vai trò và hồ sơ hành nghề / chuyên khoa hiện tại")
        .Produces<CurrentUserResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
