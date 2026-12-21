using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.GetCaseVitalSigns;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.GetVitalsQueue;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.UpsertVitalSigns;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record UpsertVitalSignsRequest(
    decimal? HeightCm,
    decimal? WeightKg,
    short? PulseRate,
    short? SystolicBp,
    short? DiastolicBp,
    short? RespiratoryRate,
    decimal? TemperatureC,
    short? PhysicalClassification,
    string? ExtraMetricsJson = null,
    Guid? PractitionerId = null,
    int? RowVersion = null,
    string? Reason = null);

internal static class VitalSignsEndpoints
{
    public static void MapVitalSignsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/vitals/queue", async (
            [FromQuery] bool? measuredOnly,
            [FromQuery] bool? pendingOnly,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetVitalsQueueQuery(measuredOnly, pendingOnly, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Vital Signs Station")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("GetVitalsQueue")
        .WithSummary("Hàng đợi hồ sơ IN_PROGRESS / AMENDED cần đo hoặc đã đo thể lực và sinh hiệu")
        .Produces<IReadOnlyList<VitalSignsQueueItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        app.MapGet("/api/v1/exam-cases/{caseId:guid}/vitals", async (
            Guid caseId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCaseVitalSignsQuery(caseId), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Vital Signs Station")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Receptionist,
            KskRoles.Admin))
        .WithName("GetCaseVitalSigns")
        .WithSummary("Xem chi tiết thể lực và sinh hiệu đã đo của hồ sơ KSK")
        .Produces<VitalSignsDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapPut("/api/v1/exam-cases/{caseId:guid}/vitals", async (
            Guid caseId,
            [FromBody] UpsertVitalSignsRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpsertVitalSignsCommand(
                    caseId,
                    request.HeightCm,
                    request.WeightKg,
                    request.PulseRate,
                    request.SystolicBp,
                    request.DiastolicBp,
                    request.RespiratoryRate,
                    request.TemperatureC,
                    request.PhysicalClassification,
                    request.ExtraMetricsJson,
                    request.PractitionerId,
                    request.RowVersion,
                    request.Reason),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Vital Signs Station")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("UpsertVitalSigns")
        .WithSummary("Ghi nhận hoặc cập nhật thể lực/sinh hiệu (tự tính BMI, kiểm tra biên sinh lý và rowVersion)")
        .Produces<VitalSignsDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
