using Ksk.Modules.HealthCheck.Application.Catalog.Templates.ActivateTemplate;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.AddClinicalParameter;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.CloneTemplate;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.CreateTemplate;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.DeleteClinicalParameter;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.GetTemplateById;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.ListTemplates;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.UpdateClinicalParameter;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record CreateTemplateRequest(
    string FormCode,
    short? VersionNo,
    string Title,
    string LegalBasis,
    short MinAgeYears,
    short? MaxAgeYears,
    string ConclusionMode,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record ClinicalParameterRequest(
    Guid SpecialtyId,
    string ParamCode,
    string ParamName,
    string? SubGroup,
    string DataType,
    string? Unit,
    string? EnumOptionsJson,
    decimal? ValidMin,
    decimal? ValidMax,
    decimal? NormalMinMale,
    decimal? NormalMaxMale,
    decimal? NormalMinFemale,
    decimal? NormalMaxFemale,
    bool IsRequired = true,
    string ApplicableGender = ApplicableGenders.All,
    short DisplayOrder = 1);

internal static class TemplateEndpoints
{
    public static void MapTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/templates")
            .WithTags("Catalog — Exam Templates & Clinical Parameters");

        group.MapGet("/", async (
            [FromQuery] string? formCode,
            [FromQuery] string? status,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListTemplatesQuery(formCode, status),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("ListTemplates")
        .WithSummary("Danh sách phiên bản biểu mẫu khám sức khỏe")
        .Produces<IReadOnlyList<ExamTemplateSummaryDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/{id:guid}", async (
            Guid id,
            [FromQuery] Guid? specialtyId,
            [FromQuery] string? gender,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetTemplateByIdQuery(id, specialtyId, gender),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization()
        .WithName("GetTemplateById")
        .WithSummary("Chi tiết phiên bản biểu mẫu kèm danh sách tham số lâm sàng (?specialtyId=&gender=)")
        .Produces<ExamTemplateDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            [FromBody] CreateTemplateRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateTemplateCommand(
                    request.FormCode,
                    request.VersionNo,
                    request.Title,
                    request.LegalBasis,
                    request.MinAgeYears,
                    request.MaxAgeYears,
                    request.ConclusionMode,
                    request.EffectiveFrom,
                    request.EffectiveTo),
                cancellationToken);

            return result.ToCreatedHttpResult(t => $"/api/v1/templates/{t.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("CreateTemplate")
        .WithSummary("Tạo mới phiên bản biểu mẫu ở trạng thái DRAFT (chỉ ADMIN)")
        .Produces<ExamTemplateDetailDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/clone", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new CloneTemplateCommand(id), cancellationToken);
            return result.ToCreatedHttpResult(t => $"/api/v1/templates/{t.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("CloneTemplate")
        .WithSummary("Nhân bản biểu mẫu sang phiên bản version_no + 1 ở trạng thái DRAFT kèm toàn bộ tham số (chỉ ADMIN)")
        .Produces<ExamTemplateDetailDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/activate", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivateTemplateCommand(id), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("ActivateTemplate")
        .WithSummary("Kích hoạt phiên bản biểu mẫu sang ACTIVE, chuyển bản cũ sang RETIRED và ghi Audit Log (chỉ ADMIN)")
        .Produces<ExamTemplateDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{id:guid}/parameters", async (
            Guid id,
            [FromBody] ClinicalParameterRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AddClinicalParameterCommand(
                    id,
                    request.SpecialtyId,
                    request.ParamCode,
                    request.ParamName,
                    request.SubGroup,
                    request.DataType,
                    request.Unit,
                    request.EnumOptionsJson,
                    request.ValidMin,
                    request.ValidMax,
                    request.NormalMinMale,
                    request.NormalMaxMale,
                    request.NormalMinFemale,
                    request.NormalMaxFemale,
                    request.IsRequired,
                    request.ApplicableGender,
                    request.DisplayOrder),
                cancellationToken);

            return result.ToCreatedHttpResult(
                p => $"/api/v1/templates/{id}/parameters/{p.Id}",
                httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("AddClinicalParameter")
        .WithSummary("Thêm tham số lâm sàng vào biểu mẫu DRAFT (chỉ ADMIN)")
        .Produces<ClinicalParameterDefDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:guid}/parameters/{paramId:guid}", async (
            Guid id,
            Guid paramId,
            [FromBody] ClinicalParameterRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateClinicalParameterCommand(
                    id,
                    paramId,
                    request.SpecialtyId,
                    request.ParamCode,
                    request.ParamName,
                    request.SubGroup,
                    request.DataType,
                    request.Unit,
                    request.EnumOptionsJson,
                    request.ValidMin,
                    request.ValidMax,
                    request.NormalMinMale,
                    request.NormalMaxMale,
                    request.NormalMinFemale,
                    request.NormalMaxFemale,
                    request.IsRequired,
                    request.ApplicableGender,
                    request.DisplayOrder),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("UpdateClinicalParameter")
        .WithSummary("Cập nhật tham số lâm sàng trên biểu mẫu DRAFT (chỉ ADMIN)")
        .Produces<ClinicalParameterDefDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete("/{id:guid}/parameters/{paramId:guid}", async (
            Guid id,
            Guid paramId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new DeleteClinicalParameterCommand(id, paramId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin))
        .WithName("DeleteClinicalParameter")
        .WithSummary("Xóa tham số lâm sàng khỏi biểu mẫu DRAFT (chỉ ADMIN)")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
