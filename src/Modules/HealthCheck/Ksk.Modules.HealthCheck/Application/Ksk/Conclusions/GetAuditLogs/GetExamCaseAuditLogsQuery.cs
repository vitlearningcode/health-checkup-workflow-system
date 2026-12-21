using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.GetAuditLogs;

public sealed record GetExamCaseAuditLogsQuery(Guid ExamCaseId)
    : IRequest<Result<IReadOnlyList<ExamCaseAuditLogDto>>>;

internal sealed class GetExamCaseAuditLogsQueryHandler(
    IConclusionRepository conclusionRepository,
    IDiagnosticOrderGateway diagnosticOrderGateway)
    : IRequestHandler<GetExamCaseAuditLogsQuery, Result<IReadOnlyList<ExamCaseAuditLogDto>>>
{
    public async Task<Result<IReadOnlyList<ExamCaseAuditLogDto>>> Handle(
        GetExamCaseAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await conclusionRepository.GetCaseForConclusionAsync(request.ExamCaseId, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var diagnosticOrders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);
        var entityIds = new List<Guid> { examCase.Id };

        if (examCase.VitalSign is not null)
        {
            entityIds.Add(examCase.VitalSign.Id);
        }

        entityIds.AddRange(examCase.Stations.Select(s => s.Id));
        entityIds.AddRange(examCase.ConclusionVersions.Select(v => v.Id));
        entityIds.AddRange(diagnosticOrders.Select(d => d.Id));

        var logs = await conclusionRepository.ListAuditLogsByEntityIdsAsync(entityIds, cancellationToken);
        return Result.Success<IReadOnlyList<ExamCaseAuditLogDto>>(
            logs.Select(ConclusionMapper.ToDto).ToList());
    }
}
