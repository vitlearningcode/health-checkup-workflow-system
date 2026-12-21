using Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

internal static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/dashboard")
            .WithTags("Reporting — Management Dashboard");

        group.MapGet("/overview", async (
            [FromQuery] DateOnly? fromDate,
            [FromQuery] DateOnly? toDate,
            [FromQuery] Guid? contractId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetManagementDashboardOverviewQuery(fromDate, toDate, contractId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Admin,
            KskRoles.ClinicalDirector,
            KskRoles.ConcludingDoctor,
            KskRoles.Receptionist,
            KskRoles.Cashier))
        .WithName("GetManagementDashboardOverview")
        .WithSummary("Tổng quan Dashboard Quản trị bằng Dapper (KPI, doanh thu đầu vào/bổ sung, công nợ đoàn, phân bố Loại I–V, điểm nghẽn trạm & CLS)")
        .Produces<DashboardOverviewDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
