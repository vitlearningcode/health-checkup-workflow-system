using Ksk.Modules.HealthCheck.Application.Catalog.Packages.AddServicePackageItem;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.CreateServicePackage;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.GetServicePackageById;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.ListServicePackages;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.RemoveServicePackageItem;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.UpdateServicePackage;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record CreateServicePackageRequest(
    string PackageCode,
    string PackageName,
    Guid TemplateVersionId,
    string PurposeType,
    string ApplicableGender = ApplicableGenders.All,
    decimal BasePrice = 0m,
    bool IsActive = true);

public sealed record UpdateServicePackageRequest(
    string PackageCode,
    string PackageName,
    Guid TemplateVersionId,
    string PurposeType,
    string ApplicableGender,
    decimal BasePrice,
    bool IsActive);

public sealed record AddServicePackageItemRequest(
    string ItemType,
    Guid? SpecialtyId,
    Guid? DiagnosticServiceId,
    bool IsRequired = true,
    bool AllowExemption = false,
    string ApplicableGender = ApplicableGenders.All,
    decimal? ItemPriceSnapshot = null);

internal static class ServicePackageEndpoints
{
    public static void MapServicePackageEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/service-packages")
            .WithTags("Catalog — Service Packages & Package Items");

        group.MapGet("/", async (
            [FromQuery] string? purposeType,
            [FromQuery] string? gender,
            [FromQuery] bool? activeOnly,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListServicePackagesQuery(purposeType, gender, activeOnly),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("ListServicePackages")
        .WithSummary("Danh sách gói khám dịch vụ kèm chi tiết hạng mục và tổng giá lẻ totalRetailPrice")
        .Produces<IReadOnlyList<ServicePackageDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetServicePackageByIdQuery(id),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("GetServicePackageById")
        .WithSummary("Chi tiết gói khám dịch vụ kèm danh sách chuyên khoa lá, CLS và so sánh basePrice / totalRetailPrice")
        .Produces<ServicePackageDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            [FromBody] CreateServicePackageRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateServicePackageCommand(
                    request.PackageCode,
                    request.PackageName,
                    request.TemplateVersionId,
                    request.PurposeType,
                    request.ApplicableGender,
                    request.BasePrice,
                    request.IsActive),
                cancellationToken);

            return result.ToCreatedHttpResult(p => $"/api/v1/service-packages/{p.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("CreateServicePackage")
        .WithSummary("Tạo gói khám dịch vụ mới (chỉ ADMIN)")
        .Produces<ServicePackageDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateServicePackageRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateServicePackageCommand(
                    id,
                    request.PackageCode,
                    request.PackageName,
                    request.TemplateVersionId,
                    request.PurposeType,
                    request.ApplicableGender,
                    request.BasePrice,
                    request.IsActive),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("UpdateServicePackage")
        .WithSummary("Cập nhật thông tin gói khám dịch vụ (chỉ ADMIN)")
        .Produces<ServicePackageDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/items", async (
            Guid id,
            [FromBody] AddServicePackageItemRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AddServicePackageItemCommand(
                    id,
                    request.ItemType,
                    request.SpecialtyId,
                    request.DiagnosticServiceId,
                    request.IsRequired,
                    request.AllowExemption,
                    request.ApplicableGender,
                    request.ItemPriceSnapshot),
                cancellationToken);

            return result.ToCreatedHttpResult(
                item => $"/api/v1/service-packages/{id}/items/{item.Id}",
                httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("AddServicePackageItem")
        .WithSummary("Thêm hạng mục chuyên khoa lá hoặc CLS vào gói khám, tự chụp item_price_snapshot nếu không truyền (chỉ ADMIN)")
        .Produces<ServicePackageItemDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete("/{id:guid}/items/{itemId:guid}", async (
            Guid id,
            Guid itemId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RemoveServicePackageItemCommand(id, itemId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("RemoveServicePackageItem")
        .WithSummary("Xóa hạng mục khỏi gói khám dịch vụ (chỉ ADMIN)")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
