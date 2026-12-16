using System.Text.Json;
using Ksk.Modules.HealthCheck.Application.Corporate.Abstractions;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ValidateBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ExportBatchErrorReport;

public sealed record BatchErrorReportFileDto(string FileName, byte[] Content);

public sealed record ExportCorporateBatchErrorReportQuery(Guid BatchId)
    : IRequest<Result<BatchErrorReportFileDto>>;

internal sealed class ExportCorporateBatchErrorReportQueryHandler(
    IBatchImportRepository batchImportRepository,
    ICorporateBatchExcelService excelService)
    : IRequestHandler<ExportCorporateBatchErrorReportQuery, Result<BatchErrorReportFileDto>>
{
    public async Task<Result<BatchErrorReportFileDto>> Handle(
        ExportCorporateBatchErrorReportQuery request,
        CancellationToken cancellationToken)
    {
        var job = await batchImportRepository.GetByIdWithDetailsAsync(request.BatchId, cancellationToken);
        if (job is null)
        {
            return Error.NotFound(
                "BatchImport.NotFound",
                $"Không tìm thấy lô import Excel '{request.BatchId}'.");
        }

        var errorRows = job.Rows
            .Where(r => r.Status is BatchImportRowStatuses.Invalid or BatchImportRowStatuses.SkippedDuplicate)
            .OrderBy(r => r.RowNumber)
            .Select(r =>
            {
                var payload = JsonSerializer.Deserialize<BatchRowRawPayload>(
                    r.RawPayloadJson,
                    KskJsonOptions.CamelCase);

                var errors = string.IsNullOrWhiteSpace(r.ValidationErrorsJson)
                    ? []
                    : JsonSerializer.Deserialize<List<BatchRowValidationErrorDto>>(
                        r.ValidationErrorsJson,
                        KskJsonOptions.CamelCase) ?? [];

                var errorSummary = string.Join("; ", errors.Select(e => e.Message));

                return new BatchImportErrorReportRow(
                    r.RowNumber,
                    payload?.CitizenId,
                    payload?.FullName,
                    payload?.DateOfBirthRaw ?? payload?.Dob,
                    payload?.GenderRaw ?? payload?.Gender,
                    payload?.PhoneNumber,
                    payload?.CurrentProvince,
                    payload?.CurrentWard,
                    payload?.CurrentStreetAddress,
                    payload?.Occupation,
                    r.Status,
                    errorSummary);
            })
            .ToList();

        var bytes = excelService.GenerateErrorReport(job.CorporateContract.ContractCode, errorRows);
        var fileName = $"BaoCaoLoi_{job.CorporateContract.ContractCode}_{job.Id.ToString("N")[..8]}.xlsx";

        return new BatchErrorReportFileDto(fileName, bytes);
    }
}
