using Ksk.Modules.Billing.Application.Payments.ConfirmPayment;
using Ksk.Modules.Billing.Application.Payments.GetPaymentById;
using Ksk.Modules.Billing.Application.Payments.ListPayments;
using Ksk.Modules.Billing.Application.Payments.ListPendingCases;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Billing.Presentation;

public sealed record ConfirmPaymentRequest(
    Guid ExamCaseId,
    string PaymentMethod,
    decimal? Amount = null);

internal static class BillingEndpoints
{
    public static void MapBillingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/billing")
            .WithTags("Billing — Gatekeeping Mode A")
            .RequireAuthorization(policy => policy.RequireRole(KskRoles.Cashier, KskRoles.Admin));

        group.MapGet("/pending-cases", async (
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListPendingBillingCasesQuery(search), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("ListPendingBillingCases")
        .WithSummary("Danh sách hồ sơ cá nhân REGISTERED/UNPAID chờ thu phí cổng vào (CASHIER / ADMIN)")
        .Produces<IReadOnlyList<PendingBillingCaseDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/payments", async (
            [FromBody] ConfirmPaymentRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ConfirmGatekeepingPaymentCommand(
                    request.ExamCaseId,
                    request.PaymentMethod,
                    request.Amount),
                cancellationToken);

            return result.ToCreatedHttpResult(p => $"/api/v1/billing/payments/{p.Id}", httpContext);
        })
        .WithName("ConfirmGatekeepingPayment")
        .WithSummary("Xác nhận thu phí cổng vào Cách A (tạo biên lai CONFIRMED và mở khóa REGISTERED -> IN_PROGRESS) (CASHIER / ADMIN)")
        .Produces<BillingPaymentDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/payments", async (
            [FromQuery] Guid? examCaseId,
            [FromQuery] string? paymentMethod,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListPaymentsQuery(examCaseId, paymentMethod, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("ListBillingPayments")
        .WithSummary("Tra cứu lịch sử biên lai thu phí (CASHIER / ADMIN)")
        .Produces<IReadOnlyList<BillingPaymentDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/payments/{id:guid}", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetPaymentByIdQuery(id), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("GetBillingPaymentById")
        .WithSummary("Chi tiết biên lai thu phí (CASHIER / ADMIN)")
        .Produces<BillingPaymentDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
