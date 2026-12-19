using System.Text.Json;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.CancelBatchImport;

public sealed record CancelCorporateBatchImportCommand(Guid BatchId, string? Reason = null)
    : IRequest<Result<BatchImportJobDto>>;

internal sealed class CancelCorporateBatchImportCommandHandler(
    IBatchImportRepository batchImportRepository,
    IAuditLogWriter auditLogWriter)
    : IRequestHandler<CancelCorporateBatchImportCommand, Result<BatchImportJobDto>>
{
    public async Task<Result<BatchImportJobDto>> Handle(
        CancelCorporateBatchImportCommand request,
        CancellationToken cancellationToken)
    {
        var job = await batchImportRepository.GetByIdWithDetailsAsync(request.BatchId, cancellationToken);
        if (job is null)
        {
            return Error.NotFound(
                "BatchImport.NotFound",
                $"Không tìm thấy lô import Excel '{request.BatchId}'.");
        }

        var previousStatus = job.Status;
        var cancelResult = job.Cancel();
        if (cancelResult.IsFailure)
        {
            return cancelResult.Error;
        }

        await batchImportRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "CANCEL_BATCH_IMPORT",
                EntitySchema: "ksk",
                EntityName: "batch_import_jobs",
                EntityId: job.Id,
                Reason: string.IsNullOrWhiteSpace(request.Reason)
                    ? $"Hủy lô import Excel '{job.FileName}' để tải lại tệp mới"
                    : request.Reason.Trim(),
                BeforeSnapshot: JsonSerializer.Serialize(new { Status = previousStatus }, KskJsonOptions.CamelCase),
                AfterSnapshot: JsonSerializer.Serialize(new { job.Status }, KskJsonOptions.CamelCase)),
            cancellationToken);

        return CorporateMapper.ToDto(job);
    }
}
