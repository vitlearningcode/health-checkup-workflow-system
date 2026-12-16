using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.CancelExamCase;

internal sealed class CancelExamCaseCommandHandler(
    IExamCaseRepository examCaseRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter)
    : IRequestHandler<CancelExamCaseCommand, Result<ExamCaseDetailDto>>
{
    public async Task<Result<ExamCaseDetailDto>> Handle(
        CancelExamCaseCommand request,
        CancellationToken cancellationToken)
    {
        var examCase = await examCaseRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.Id}'.");
        }

        var previousStatus = examCase.Status;
        var cancelResult = examCase.Cancel(request.CancelReason);
        if (cancelResult.IsFailure)
        {
            return cancelResult.Error;
        }

        await examCaseRepository.SaveChangesAsync(cancellationToken);
        await diagnosticOrderGateway.CancelPendingOrdersByExamCaseAsync(examCase.Id, cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "CANCEL_CASE",
                EntitySchema: "ksk",
                EntityName: "exam_cases",
                EntityId: examCase.Id,
                Reason: examCase.CancelReason,
                BeforeSnapshot: JsonSerializer.Serialize(new { Status = previousStatus }, KskJsonOptions.CamelCase),
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    examCase.Status,
                    examCase.CancelReason
                }, KskJsonOptions.CamelCase)),
            cancellationToken);

        var specialtyIds = examCase.Stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);

        return ExamCaseMapper.ToDetailDto(examCase, specialties, orders);
    }
}
