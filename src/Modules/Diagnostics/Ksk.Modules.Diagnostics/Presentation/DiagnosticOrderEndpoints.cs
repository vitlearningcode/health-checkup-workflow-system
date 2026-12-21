using Ksk.Modules.Diagnostics.Application.Orders.AddSupplementalOrder;
using Ksk.Modules.Diagnostics.Application.Orders.CancelOrder;
using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.Diagnostics.Application.Orders.EnterResult;
using Ksk.Modules.Diagnostics.Application.Orders.GetById;
using Ksk.Modules.Diagnostics.Application.Orders.GetQueue;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Diagnostics.Presentation;

public sealed record AddSupplementalDiagnosticOrderRequest(
    Guid ExamCaseId,
    Guid DiagnosticServiceId,
    Guid? OrderedFromStationId = null,
    bool? IsRequired = true,
    string? Reason = null);

public sealed record EnterDiagnosticOrderResultRequest(
    decimal? ResultNumeric,
    string? ResultText,
    string? ResultDetailsJson,
    string? AbnormalFlag,
    string? AttachmentUrl,
    int RowVersion,
    Guid? PractitionerId = null,
    string? Reason = null);

public sealed record CancelDiagnosticOrderRequest(
    string CancelReason,
    int? RowVersion = null);

internal static class DiagnosticOrderEndpoints
{
    public static void MapDiagnosticOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/diagnostic-orders")
            .WithTags("Diagnostics — Orders & Results");

        group.MapPost("/supplemental", async (
            [FromBody] AddSupplementalDiagnosticOrderRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AddSupplementalDiagnosticOrderCommand(
                    request.ExamCaseId,
                    request.DiagnosticServiceId,
                    request.OrderedFromStationId,
                    request.IsRequired,
                    request.Reason),
                cancellationToken);

            return result.ToCreatedHttpResult(o => $"/api/v1/diagnostic-orders/{o.OrderId}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.DiagnosticDoctor,
            KskRoles.Admin))
        .WithName("AddSupplementalDiagnosticOrder")
        .WithSummary("Chỉ định bổ sung dịch vụ CLS ngoài gói (DOCTOR_SUPPLEMENTAL, chụp giá/ngưỡng tham chiếu, kéo READY_FOR_CONCLUSION -> IN_PROGRESS)")
        .Produces<DiagnosticOrderDetailDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/queue", async (
            [FromQuery] string? category,
            [FromQuery] string? status,
            [FromQuery] Guid? examCaseId,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetDiagnosticOrdersQueueQuery(category, status, examCaseId, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.LabTech,
            KskRoles.DiagnosticDoctor,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("GetDiagnosticOrdersQueue")
        .WithSummary("Hàng đợi phiếu cận lâm sàng (lọc theo category, status, examCaseId hoặc từ khóa mã hồ sơ/CCCD/họ tên)")
        .Produces<IReadOnlyList<DiagnosticOrderQueueItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{orderId:guid}", async (
            Guid orderId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetDiagnosticOrderByIdQuery(orderId), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.LabTech,
            KskRoles.DiagnosticDoctor,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Nurse,
            KskRoles.Admin))
        .WithName("GetDiagnosticOrderById")
        .WithSummary("Chi tiết phiếu CLS kèm ngưỡng tham chiếu đã chụp và kết quả hiện tại")
        .Produces<DiagnosticOrderDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{orderId:guid}/result", async (
            Guid orderId,
            [FromBody] EnterDiagnosticOrderResultRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new EnterDiagnosticOrderResultCommand(
                    orderId,
                    request.ResultNumeric,
                    request.ResultText,
                    request.ResultDetailsJson,
                    request.AbnormalFlag,
                    request.AttachmentUrl,
                    request.RowVersion,
                    request.PractitionerId,
                    request.Reason),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.LabTech,
            KskRoles.DiagnosticDoctor,
            KskRoles.Admin))
        .WithName("EnterDiagnosticOrderResult")
        .WithSummary("Nhập hoặc cập nhật kết quả CLS (NUMERIC/TEXT/ENUM/PANEL_JSON, tự đánh cờ bất thường theo giới tính)")
        .Produces<DiagnosticOrderDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{orderId:guid}/cancel", async (
            Guid orderId,
            [FromBody] CancelDiagnosticOrderRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CancelDiagnosticOrderCommand(orderId, request.CancelReason, request.RowVersion),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.LabTech,
            KskRoles.DiagnosticDoctor,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("CancelDiagnosticOrder")
        .WithSummary("Hủy phiếu CLS chưa trả kết quả kèm lý do bắt buộc và ghi audit log")
        .Produces<DiagnosticOrderDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
