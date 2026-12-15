using Ksk.Modules.Diagnostics.Application.Services.CreateDiagnosticService;
using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.Modules.Diagnostics.Application.Services.ListDiagnosticServices;
using Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticService;
using Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticServicePrice;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Diagnostics.Presentation;

public sealed record CreateDiagnosticServiceRequest(
    string ServiceCode,
    string ServiceName,
    string Category,
    string ResultDataType,
    string? Unit,
    decimal? RefMinMale,
    decimal? RefMaxMale,
    decimal? RefMinFemale,
    decimal? RefMaxFemale,
    string? RefTextNormal,
    decimal DefaultPrice = 0m,
    bool IsActive = true);

public sealed record UpdateDiagnosticServiceRequest(
    string ServiceCode,
    string ServiceName,
    string Category,
    string ResultDataType,
    string? Unit,
    decimal? RefMinMale,
    decimal? RefMaxMale,
    decimal? RefMinFemale,
    decimal? RefMaxFemale,
    string? RefTextNormal,
    decimal DefaultPrice,
    bool IsActive);

public sealed record UpdateDiagnosticServicePriceRequest(decimal DefaultPrice);

internal static class DiagnosticServiceEndpoints
{
    public static void MapDiagnosticServiceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/diagnostic-services")
            .WithTags("Diagnostics — Service Catalog & Pricing");

        group.MapGet("/", async (
            [FromQuery] string? category,
            [FromQuery] bool? activeOnly,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListDiagnosticServicesQuery(category, activeOnly, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("ListDiagnosticServices")
        .WithSummary("Tra cứu danh mục dịch vụ cận lâm sàng theo nhóm, trạng thái hoặc từ khóa")
        .Produces<IReadOnlyList<DiagnosticServiceDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/", async (
            [FromBody] CreateDiagnosticServiceRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateDiagnosticServiceCommand(
                    request.ServiceCode,
                    request.ServiceName,
                    request.Category,
                    request.ResultDataType,
                    request.Unit,
                    request.RefMinMale,
                    request.RefMaxMale,
                    request.RefMinFemale,
                    request.RefMaxFemale,
                    request.RefTextNormal,
                    request.DefaultPrice,
                    request.IsActive),
                cancellationToken);

            return result.ToCreatedHttpResult(d => $"/api/v1/diagnostic-services/{d.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("CreateDiagnosticService")
        .WithSummary("Tạo dịch vụ cận lâm sàng mới (chỉ ADMIN)")
        .Produces<DiagnosticServiceDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateDiagnosticServiceRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateDiagnosticServiceCommand(
                    id,
                    request.ServiceCode,
                    request.ServiceName,
                    request.Category,
                    request.ResultDataType,
                    request.Unit,
                    request.RefMinMale,
                    request.RefMaxMale,
                    request.RefMinFemale,
                    request.RefMaxFemale,
                    request.RefTextNormal,
                    request.DefaultPrice,
                    request.IsActive),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("UpdateDiagnosticService")
        .WithSummary("Cập nhật thông tin dịch vụ cận lâm sàng (chỉ ADMIN)")
        .Produces<DiagnosticServiceDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id:guid}/price", async (
            Guid id,
            [FromBody] UpdateDiagnosticServicePriceRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateDiagnosticServicePriceCommand(id, request.DefaultPrice),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("UpdateDiagnosticServicePrice")
        .WithSummary("Cập nhật đơn giá mặc định dịch vụ cận lâm sàng, bảo toàn price_snapshot lịch sử (chỉ ADMIN)")
        .Produces<DiagnosticServiceDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
