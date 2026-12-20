using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.AddSupplementalStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.BatchExamineInternalMedicine;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExemptStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.GetDetail;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.GetQueue;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ReopenStation;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record ExamineStationRequest(
    string TargetStatus,
    string? SpecialtyConclusion,
    short? SpecialtyClassification,
    IReadOnlyList<ParameterObservationInput> Observations,
    int RowVersion,
    string? Reason = null);

public sealed record BatchExamineInternalMedicineRequest(
    IReadOnlyList<InternalMedicineStationExamineItem> Items,
    string? Reason = null);

public sealed record ExemptStationRequest(
    string ExemptionReason,
    int? RowVersion = null);

public sealed record ReopenStationRequest(
    string Reason,
    int? RowVersion = null);

public sealed record AddSupplementalStationRequest(
    Guid SpecialtyId,
    bool? IsRequired = true,
    string? Reason = null);

internal static class ClinicalStationEndpoints
{
    public static void MapClinicalStationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/clinical-stations/queue", async (
            [FromQuery] Guid? specialtyId,
            [FromQuery] string? stationStatus,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetClinicalStationsQueueQuery(specialtyId, stationStatus, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("GetClinicalStationsQueue")
        .WithSummary("Hàng đợi trạm khám chuyên khoa đang mở, tự động lọc theo chuyên khoa lá bác sĩ được phân công")
        .Produces<IReadOnlyList<ClinicalStationQueueItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        app.MapGet("/api/v1/exam-cases/{caseId:guid}/stations/{stationId:guid}", async (
            Guid caseId,
            Guid stationId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetClinicalStationDetailQuery(caseId, stationId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Nurse,
            KskRoles.Admin))
        .WithName("GetClinicalStationDetail")
        .WithSummary("Chi tiết trạm khám kèm danh sách tham số biểu mẫu động (đã lọc theo giới tính) và kết quả đã lưu")
        .Produces<ClinicalStationDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapPut("/api/v1/exam-cases/{caseId:guid}/stations/{stationId:guid}/examine", async (
            Guid caseId,
            Guid stationId,
            [FromBody] ExamineStationRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ExamineStationCommand(
                    caseId,
                    stationId,
                    request.TargetStatus,
                    request.SpecialtyConclusion,
                    request.SpecialtyClassification,
                    request.Observations,
                    request.RowVersion,
                    request.Reason),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("ExamineClinicalStation")
        .WithSummary("Lưu nháp (IN_PROGRESS) hoặc hoàn tất (COMPLETED) trạm khám chuyên khoa (bảo vệ 2 lớp GPHN + rowVersion)")
        .Produces<ClinicalStationDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        app.MapPost("/api/v1/exam-cases/{caseId:guid}/stations/internal-medicine/batch-examine", async (
            Guid caseId,
            [FromBody] BatchExamineInternalMedicineRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new BatchExamineInternalMedicineCommand(caseId, request.Items, request.Reason),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("BatchExamineInternalMedicine")
        .WithSummary("Ký gom/lưu đồng thời nhiều mục con Nội khoa (a..h) trong cùng 1 transaction cho bác sĩ khoa cha NOI")
        .Produces<IReadOnlyList<ClinicalStationDetailDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        app.MapPost("/api/v1/exam-cases/{caseId:guid}/stations/{stationId:guid}/exempt", async (
            Guid caseId,
            Guid stationId,
            [FromBody] ExemptStationRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ExemptStationCommand(caseId, stationId, request.ExemptionReason, request.RowVersion),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("ExemptClinicalStation")
        .WithSummary("Đánh dấu miễn khám (EXEMPTED) theo cấu hình allowExemption kèm lý do bắt buộc và ghi audit log")
        .Produces<ClinicalStationDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        app.MapPost("/api/v1/exam-cases/{caseId:guid}/stations/{stationId:guid}/reopen", async (
            Guid caseId,
            Guid stationId,
            [FromBody] ReopenStationRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ReopenStationCommand(caseId, stationId, request.Reason, request.RowVersion),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("ReopenClinicalStation")
        .WithSummary("Mở lại trạm COMPLETED / EXEMPTED về IN_PROGRESS (tự kéo lùi READY_FOR_CONCLUSION -> IN_PROGRESS)")
        .Produces<ClinicalStationDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        app.MapPost("/api/v1/exam-cases/{caseId:guid}/stations/supplemental", async (
            Guid caseId,
            [FromBody] AddSupplementalStationRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AddSupplementalStationCommand(caseId, request.SpecialtyId, request.IsRequired, request.Reason),
                cancellationToken);

            return result.ToCreatedHttpResult(
                s => $"/api/v1/exam-cases/{caseId}/stations/{s.Id}",
                httpContext);
        })
        .WithTags("KSK — Parallel Specialty Exam")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("AddSupplementalStation")
        .WithSummary("Chỉ định bổ sung chuyên khoa ngoài gói (DOCTOR_SUPPLEMENTAL, tự chụp defaultPrice, kéo READY_FOR_CONCLUSION -> IN_PROGRESS)")
        .Produces<StationExecutionDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
