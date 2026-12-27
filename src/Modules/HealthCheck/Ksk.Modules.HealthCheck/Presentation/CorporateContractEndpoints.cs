using Ksk.Modules.HealthCheck.Application.Corporate.Abstractions;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.CancelBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.CommitBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ExportBatchErrorReport;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.GetBatchImportJob;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ValidateBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.CheckIn.GetCheckInQueue;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.CreateContract;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.GetContractById;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.ListContracts;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.UpdateContract;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Reporting.Excel;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record UpsertCorporateContractRequest(
    string ContractCode,
    string CompanyName,
    string TaxCode,
    string ContactPerson,
    string ContactPhone,
    Guid DefaultPackageMaleId,
    Guid DefaultPackageFemaleId,
    int ExpectedHeadcount,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status = CorporateContractStatuses.Active);

public sealed record CancelBatchImportRequest(string? Reason = null);

internal static class CorporateContractEndpoints
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static void MapCorporateContractEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/corporate-contracts")
            .WithTags("KSK — Corporate Contracts, Batch Import & Check-in")
            .RequireAuthorization(policy => policy.RequireRole(KskRoles.Receptionist, KskRoles.Admin));

        group.MapGet("/", async (
            [FromQuery] string? status,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListCorporateContractsQuery(status, search), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("ListCorporateContracts")
        .WithSummary("Danh sách hợp đồng khám sức khỏe doanh nghiệp (RECEPTIONIST / ADMIN)")
        .Produces<IReadOnlyList<CorporateContractDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCorporateContractByIdQuery(id), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("GetCorporateContractById")
        .WithSummary("Chi tiết hợp đồng khám đoàn và gói mặc định Nam/Nữ (RECEPTIONIST / ADMIN)")
        .Produces<CorporateContractDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            [FromBody] UpsertCorporateContractRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateCorporateContractCommand(
                    request.ContractCode,
                    request.CompanyName,
                    request.TaxCode,
                    request.ContactPerson,
                    request.ContactPhone,
                    request.DefaultPackageMaleId,
                    request.DefaultPackageFemaleId,
                    request.ExpectedHeadcount,
                    request.StartDate,
                    request.EndDate,
                    request.Status),
                cancellationToken);

            return result.ToCreatedHttpResult(c => $"/api/v1/corporate-contracts/{c.Id}", httpContext);
        })
        .WithName("CreateCorporateContract")
        .WithSummary("Tạo hợp đồng khám sức khỏe doanh nghiệp mới (RECEPTIONIST / ADMIN)")
        .Produces<CorporateContractDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpsertCorporateContractRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateCorporateContractCommand(
                    id,
                    request.ContractCode,
                    request.CompanyName,
                    request.TaxCode,
                    request.ContactPerson,
                    request.ContactPhone,
                    request.DefaultPackageMaleId,
                    request.DefaultPackageFemaleId,
                    request.ExpectedHeadcount,
                    request.StartDate,
                    request.EndDate,
                    request.Status),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("UpdateCorporateContract")
        .WithSummary("Cập nhật hợp đồng khám sức khỏe doanh nghiệp (RECEPTIONIST / ADMIN)")
        .Produces<CorporateContractDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/import-template", (ICorporateBatchExcelService excelService) =>
        {
            var bytes = excelService.GenerateImportTemplate();
            return Microsoft.AspNetCore.Http.Results.File(
                bytes,
                ExcelContentType,
                "Mau_Import_NhanSu_KhamDoan.xlsx");
        })
        .WithName("DownloadCorporateImportTemplate")
        .WithSummary("Tải tệp Excel (.xlsx) mẫu chuẩn cột để nhập danh sách nhân sự đoàn")
        .Produces(StatusCodes.Status200OK, contentType: ExcelContentType);

        const long maxExcelUploadBytes = 10 * 1024 * 1024;

        group.MapPost("/{contractId:guid}/batch-imports/validate", async (
            Guid contractId,
            IFormFile file,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (file is null || file.Length == 0)
            {
                return ResultHttpMapper.ToProblemResult(
                    Ksk.SharedKernel.Results.Error.Validation(
                        "BatchImport.EmptyFile",
                        "Tệp Excel tải lên không có dữ liệu."),
                    httpContext);
            }

            if (file.Length > maxExcelUploadBytes)
            {
                return ResultHttpMapper.ToProblemResult(
                    Ksk.SharedKernel.Results.Error.Validation(
                        "BatchImport.FileTooLarge",
                        "Dung lượng tệp Excel vượt quá giới hạn cho phép (10 MB)."),
                    httpContext);
            }

            using var ms = new MemoryStream((int)Math.Min(file.Length, maxExcelUploadBytes));
            await file.CopyToAsync(ms, cancellationToken);

            var result = await sender.Send(
                new ValidateCorporateBatchImportCommand(contractId, file.FileName, ms.ToArray()),
                cancellationToken);

            return result.ToCreatedHttpResult(
                job => $"/api/v1/corporate-contracts/batch-imports/{job.Id}",
                httpContext);
        })
        .WithMetadata(new RequestSizeLimitAttribute(maxExcelUploadBytes))
        .DisableAntiforgery()
        .WithName("ValidateCorporateBatchImport")
        .WithSummary("Tải lên tệp Excel danh sách nhân sự đoàn, kiểm tra SHA-256 chống trùng và validate từng dòng")
        .Produces<BatchImportJobDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/batch-imports/{batchId:guid}", async (
            Guid batchId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetBatchImportJobQuery(batchId), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("GetBatchImportJob")
        .WithSummary("Xem chi tiết trạng thái lô import Excel và kết quả từng dòng")
        .Produces<BatchImportJobDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/batch-imports/{batchId:guid}/cancel", async (
            Guid batchId,
            [FromBody] CancelBatchImportRequest? request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CancelCorporateBatchImportCommand(batchId, request?.Reason),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("CancelCorporateBatchImport")
        .WithSummary("Hủy lô import đang VALIDATED để HR sửa file/gói và upload lại cùng file không vướng SHA-256")
        .Produces<BatchImportJobDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/batch-imports/{batchId:guid}/error-report", async (
            Guid batchId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ExportCorporateBatchErrorReportQuery(batchId),
                cancellationToken);

            if (result.IsFailure)
            {
                return ResultHttpMapper.ToProblemResult(result.Error, httpContext);
            }

            return Microsoft.AspNetCore.Http.Results.File(
                result.Value.Content,
                ExcelContentType,
                result.Value.FileName);
        })
        .WithName("ExportCorporateBatchErrorReport")
        .WithSummary("Xuất tệp Excel phản hồi các dòng INVALID và SKIPPED_DUPLICATE kèm lý do lỗi cho HR")
        .Produces(StatusCodes.Status200OK, contentType: ExcelContentType)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/batch-imports/{batchId:guid}/commit", async (
            Guid batchId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CommitCorporateBatchImportCommand(batchId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("CommitCorporateBatchImport")
        .WithSummary("Xác nhận Commit các dòng VALID: tạo bệnh nhân, hồ sơ REGISTERED (CONTRACT_DEBT), trạm khám và CLS")
        .Produces<BatchImportJobDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/{contractId:guid}/check-in-queue", async (
            Guid contractId,
            [FromQuery] string? search,
            [FromQuery] bool? checkedIn,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetCorporateCheckInQueueQuery(contractId, search, checkedIn),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("GetCorporateCheckInQueue")
        .WithSummary("Danh sách nhân sự thuộc hợp đồng khám đoàn tại quầy Check-in (lọc theo tên/CCCD/trạng thái check-in)")
        .Produces<IReadOnlyList<CorporateCheckInQueueItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/api/v1/corporate-contracts/{contractId:guid}/summary-report", async (
            Guid contractId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ExportCorporateSummaryReportQuery(contractId), cancellationToken);
            if (result.IsFailure)
            {
                return ResultHttpMapper.ToProblemResult(result.Error, httpContext);
            }

            return Microsoft.AspNetCore.Http.Results.File(
                result.Value.Content,
                result.Value.ContentType,
                result.Value.FileName);
        })
        .WithTags("KSK — Corporate Contracts, Batch Import & Check-in")
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Admin,
            KskRoles.Receptionist,
            KskRoles.ClinicalDirector,
            KskRoles.ConcludingDoctor,
            KskRoles.Cashier))
        .WithName("ExportCorporateSummaryReport")
        .WithSummary("Xuất báo cáo tổng hợp Excel (.xlsx) khám đoàn gồm 2 sheet: Tong_Hop và Danh_Sach_Ket_Qua")
        .Produces(StatusCodes.Status200OK, contentType: ExcelContentType)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
