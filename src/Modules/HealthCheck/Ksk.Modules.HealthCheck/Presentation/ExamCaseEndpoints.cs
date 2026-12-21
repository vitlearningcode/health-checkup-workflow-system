using Ksk.Modules.HealthCheck.Application.Corporate.CheckIn.CheckInCorporateCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.CancelExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.GetExamCaseById;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.ListExamCases;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.RegisterIndividualExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record RegisterIndividualExamCaseRequest(
    Guid PatientId,
    string PurposeType,
    Guid? ServicePackageId,
    IReadOnlyList<Guid>? ExtraSpecialtyIds,
    IReadOnlyList<Guid>? ExtraDiagnosticServiceIds,
    bool? RequiresVitals,
    string? SubjectCategory,
    string? PaymentSource,
    string? ExamReason,
    GuardianSnapshotDto? GuardianSnapshot,
    string? PortraitImageUrl,
    MedicalHistoryPayloadDto? MedicalHistory,
    bool ConsentAccepted = true);

public sealed record CancelExamCaseRequest(string CancelReason);

public sealed record CheckInCorporateCaseRequest(
    MedicalHistoryPayloadDto? MedicalHistory = null,
    string? PortraitImageUrl = null);

internal static class ExamCaseEndpoints
{
    public static void MapExamCaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/exam-cases")
            .WithTags("KSK — Individual Reception & Exam Cases");

        group.MapGet("/", async (
            [FromQuery] string? status,
            [FromQuery] string? examMode,
            [FromQuery] string? purposeType,
            [FromQuery] string? billingStatus,
            [FromQuery] Guid? corporateContractId,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListExamCasesQuery(status, examMode, purposeType, billingStatus, corporateContractId, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Receptionist,
            KskRoles.Admin,
            KskRoles.Cashier,
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector))
        .WithName("ListExamCases")
        .WithSummary("Danh sách hồ sơ KSK theo bộ lọc trạng thái, chế độ khám, mục đích, thanh toán hoặc từ khóa")
        .Produces<IReadOnlyList<ExamCaseListItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetExamCaseByIdQuery(id), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Receptionist,
            KskRoles.Admin,
            KskRoles.Cashier,
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector))
        .WithName("GetExamCaseById")
        .WithSummary("Chi tiết hồ sơ KSK gồm snapshot bệnh nhân, tiền sử 22 câu, trạm khám, CLS và tổng chi phí")
        .Produces<ExamCaseDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/readiness", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetExamCaseReadinessQuery(id), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Admin,
            KskRoles.ClinicalDirector,
            KskRoles.ConcludingDoctor,
            KskRoles.SpecialtyDoctor,
            KskRoles.Nurse,
            KskRoles.Receptionist))
        .WithName("GetExamCaseReadiness")
        .WithSummary("Kiểm tra điều kiện sẵn sàng kết luận (Guard Check) và đánh giá phân loại sức khỏe sơ bộ (Worst-Case Rule Engine)")
        .Produces<ExamCaseReadinessEvaluationDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/individual", async (
            [FromBody] RegisterIndividualExamCaseRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RegisterIndividualExamCaseCommand(
                    request.PatientId,
                    request.PurposeType,
                    request.ServicePackageId,
                    request.ExtraSpecialtyIds,
                    request.ExtraDiagnosticServiceIds,
                    request.RequiresVitals,
                    request.SubjectCategory,
                    request.PaymentSource,
                    request.ExamReason,
                    request.GuardianSnapshot,
                    request.PortraitImageUrl,
                    request.MedicalHistory,
                    request.ConsentAccepted),
                cancellationToken);

            return result.ToCreatedHttpResult(c => $"/api/v1/exam-cases/{c.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Receptionist, KskRoles.Admin))
        .WithName("RegisterIndividualExamCase")
        .WithSummary("Tiếp nhận hồ sơ khám sức khỏe cá nhân (theo gói hoặc ON_DEMAND chọn lẻ khoa/CLS) (RECEPTIONIST / ADMIN)")
        .Produces<ExamCaseDetailDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{id:guid}/cancel", async (
            Guid id,
            [FromBody] CancelExamCaseRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CancelExamCaseCommand(id, request.CancelReason),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Receptionist, KskRoles.Admin))
        .WithName("CancelExamCase")
        .WithSummary("Hủy hồ sơ KSK khi đang ở trạng thái REGISTERED hoặc IN_PROGRESS kèm lý do bắt buộc (RECEPTIONIST / ADMIN)")
        .Produces<ExamCaseDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{id:guid}/check-in", async (
            Guid id,
            [FromBody] CheckInCorporateCaseRequest? request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CheckInCorporateCaseCommand(
                    id,
                    request?.MedicalHistory,
                    request?.PortraitImageUrl),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Receptionist, KskRoles.Admin))
        .WithName("CheckInCorporateCase")
        .WithSummary("Check-in nhân sự khám đoàn tại quầy: lưu 22 câu tiền sử, mở khóa REGISTERED -> IN_PROGRESS và ghi nhận công nợ CORPORATE_DEBT (RECEPTIONIST / ADMIN)")
        .Produces<ExamCaseDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
