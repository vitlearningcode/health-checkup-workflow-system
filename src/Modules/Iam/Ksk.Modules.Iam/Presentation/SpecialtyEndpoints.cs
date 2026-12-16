using Ksk.Modules.Iam.Application.Specialties.CreateSpecialty;
using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.Modules.Iam.Application.Specialties.ListSpecialties;
using Ksk.Modules.Iam.Application.Specialties.UpdateSpecialty;
using Ksk.Modules.Iam.Application.Specialties.UpdateSpecialtyPrice;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Iam.Presentation;

public sealed record CreateSpecialtyRequest(
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    bool IsLeaf = true,
    decimal DefaultPrice = 0m,
    short DisplayOrder = 1,
    bool IsActive = true);

public sealed record UpdateSpecialtyRequest(
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    bool IsLeaf,
    decimal DefaultPrice,
    short DisplayOrder,
    bool IsActive);

public sealed record UpdateSpecialtyPriceRequest(decimal DefaultPrice);

internal static class SpecialtyEndpoints
{
    public static void MapSpecialtyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/specialties")
            .WithTags("IAM — Specialties & Retail Pricing");

        group.MapGet("/", async (
            [FromQuery] bool? tree,
            [FromQuery] bool? onlyLeaf,
            [FromQuery] bool? activeOnly,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListSpecialtiesQuery(
                    tree ?? false,
                    onlyLeaf ?? false,
                    activeOnly ?? false),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("ListSpecialties")
        .WithSummary("Tra cứu danh mục chuyên khoa 2 tầng (?tree=true hoặc ?onlyLeaf=true&activeOnly=true)")
        .Produces<IReadOnlyList<SpecialtyDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/", async (
            [FromBody] CreateSpecialtyRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateSpecialtyCommand(
                    request.ParentSpecialtyId,
                    request.Code,
                    request.Name,
                    request.IsLeaf,
                    request.DefaultPrice,
                    request.DisplayOrder,
                    request.IsActive),
                cancellationToken);

            return result.ToCreatedHttpResult(s => $"/api/v1/specialties/{s.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("CreateSpecialty")
        .WithSummary("Thêm chuyên khoa mới theo cây 2 tầng (chỉ ADMIN)")
        .Produces<SpecialtyDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateSpecialtyRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateSpecialtyCommand(
                    id,
                    request.ParentSpecialtyId,
                    request.Code,
                    request.Name,
                    request.IsLeaf,
                    request.DefaultPrice,
                    request.DisplayOrder,
                    request.IsActive),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("UpdateSpecialty")
        .WithSummary("Cập nhật thông tin chuyên khoa 2 tầng (chỉ ADMIN)")
        .Produces<SpecialtyDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPatch("/{id:guid}/price", async (
            Guid id,
            [FromBody] UpdateSpecialtyPriceRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateSpecialtyPriceCommand(id, request.DefaultPrice),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("UpdateSpecialtyPrice")
        .WithSummary("Định giá khám lẻ mặc định cho chuyên khoa lá (chỉ ADMIN)")
        .Produces<SpecialtyDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
