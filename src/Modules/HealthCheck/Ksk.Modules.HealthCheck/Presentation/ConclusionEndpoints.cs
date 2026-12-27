using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.ConcludeExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.GetAuditLogs;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.GetConclusionReview;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.GetConclusionsQueue;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.OpenAmendment;
using Ksk.Modules.HealthCheck.Application.Reporting.Pdf;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record ConcludeExamCaseRequest(
    short? FinalClassification,
    string? OverrideReason,
    string? CurrentDiseasesSummary,
    string? Recommendations,
    string? StructuredConclusionJson,
    DateOnly? ValidUntilDate,
    int RowVersion,
    Guid? PractitionerId = null,
    Guid? ApprovedByPractitionerId = null);

public sealed record OpenExamCaseAmendmentRequest(
    string AmendmentReason,
    int? RowVersion = null,
    Guid? PractitionerId = null);

internal static class ConclusionEndpoints
{
    public static void MapConclusionEndpoints(this IEndpointRouteBuilder app)
    {
        var conclusionsGroup = app.MapGroup("/api/v1/conclusions")
            .WithTags("KSK — Conclusions, Amendments & Audit Trail");

        conclusionsGroup.MapGet("/queue", async (
            [FromQuery] string? status,
            [FromQuery] string? purposeType,
            [FromQuery] Guid? corporateContractId,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetConclusionsQueueQuery(status, purposeType, corporateContractId, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("GetConclusionsQueue")
        .WithSummary("Hàng đợi Bác sĩ Kết luận (mặc định READY_FOR_CONCLUSION và AMENDED, kèm phân loại gợi ý và số cảnh báo bất thường)")
        .Produces<IReadOnlyList<ConclusionQueueItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        var caseGroup = app.MapGroup("/api/v1/exam-cases")
            .WithTags("KSK — Conclusions, Amendments & Audit Trail");

        caseGroup.MapGet("/{caseId:guid}/conclusion-review", async (
            Guid caseId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetExamCaseConclusionReviewQuery(caseId), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("GetExamCaseConclusionReview")
        .WithSummary("Tổng hợp đầy đủ dữ liệu rà soát cho bàn Kết luận (tiền sử, sinh hiệu, 14 chuyên khoa, CLS, Guard Check, Rule Engine, lịch sử phiên bản)")
        .Produces<ExamCaseConclusionReviewDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        caseGroup.MapPost("/{caseId:guid}/conclude", async (
            Guid caseId,
            [FromBody] ConcludeExamCaseRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ConcludeExamCaseCommand(
                    caseId,
                    request.FinalClassification,
                    request.OverrideReason,
                    request.CurrentDiseasesSummary,
                    request.Recommendations,
                    request.StructuredConclusionJson,
                    request.ValidUntilDate,
                    request.RowVersion,
                    request.PractitionerId,
                    request.ApprovedByPractitionerId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("ConcludeExamCase")
        .WithSummary("Ký kết luận v1 hoặc chốt bản đính chính v2+, khóa hồ sơ CONCLUDED_LOCKED và ghi Audit Log (yêu cầu GPHN + can_conclude_ksk)")
        .Produces<ConclusionVersionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        caseGroup.MapPost("/{caseId:guid}/amend", async (
            Guid caseId,
            [FromBody] OpenExamCaseAmendmentRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new OpenExamCaseAmendmentCommand(
                    caseId,
                    request.AmendmentReason,
                    request.RowVersion,
                    request.PractitionerId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector,
            KskRoles.Admin))
        .WithName("OpenExamCaseAmendment")
        .WithSummary("Mở đính chính hồ sơ CONCLUDED_LOCKED → AMENDED (bắt buộc lý do >= 10 ký tự và GPHN hợp lệ)")
        .Produces<OpenExamCaseAmendmentResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        caseGroup.MapGet("/{caseId:guid}/audit-logs", async (
            Guid caseId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetExamCaseAuditLogsQuery(caseId), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Admin,
            KskRoles.ClinicalDirector,
            KskRoles.ConcludingDoctor,
            KskRoles.Receptionist))
        .WithName("GetExamCaseAuditLogs")
        .WithSummary("Tra cứu nhật ký kiểm toán bất biến (audit.audit_logs) của hồ sơ khám")
        .Produces<IReadOnlyList<ExamCaseAuditLogDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        caseGroup.MapGet("/{caseId:guid}/pdf", async (
            Guid caseId,
            [FromQuery] Guid? versionId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ExportExamCaseMau03PdfQuery(caseId, versionId), cancellationToken);
            if (result.IsFailure)
            {
                return ResultHttpMapper.ToProblemResult(result.Error, httpContext);
            }

            return Microsoft.AspNetCore.Http.Results.File(
                result.Value.Content,
                result.Value.ContentType,
                result.Value.FileName);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Admin,
            KskRoles.ClinicalDirector,
            KskRoles.ConcludingDoctor,
            KskRoles.Receptionist))
        .WithName("ExportExamCaseMau03Pdf")
        .WithSummary("Xuất Giấy khám sức khỏe Mẫu số 03 (Phụ lục XXIV — TT 25/2026/TT-BYT) định dạng PDF (hỗ trợ ?versionId= in bản lưu lịch sử)")
        .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
