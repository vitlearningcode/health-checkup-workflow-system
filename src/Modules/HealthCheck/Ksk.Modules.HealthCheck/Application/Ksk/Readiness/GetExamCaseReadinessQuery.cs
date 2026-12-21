using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Readiness;

public sealed record GetExamCaseReadinessQuery(Guid ExamCaseId)
    : IRequest<Result<ExamCaseReadinessEvaluationDto>>;

internal sealed class GetExamCaseReadinessQueryHandler(
    IClinicalStationRepository stationRepository,
    ICaseReadinessEvaluator readinessEvaluator,
    IHealthClassificationRuleEngine ruleEngine,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway)
    : IRequestHandler<GetExamCaseReadinessQuery, Result<ExamCaseReadinessEvaluationDto>>
{
    public async Task<Result<ExamCaseReadinessEvaluationDto>> Handle(
        GetExamCaseReadinessQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await stationRepository.GetCaseWithStationsAndObservationsAsync(
            request.ExamCaseId,
            cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var readiness = await readinessEvaluator.EvaluateAsync(examCase, cancellationToken);

        var specialtyIds = examCase.Stations
            .Select(s => s.SpecialtyId)
            .Distinct()
            .ToArray();

        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var paramDefsList = specialtyIds.Length > 0
            ? await stationRepository.GetTemplateParametersAsync(
                examCase.TemplateVersionId,
                specialtyIds,
                examCase.Patient.Gender,
                cancellationToken)
            : [];

        var paramDefs = paramDefsList.ToDictionary(p => p.Id);
        var diagnosticOrders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);

        var evaluation = ruleEngine.Evaluate(new HealthClassificationContext(
            examCase,
            specialties,
            paramDefs,
            diagnosticOrders));

        return new ExamCaseReadinessEvaluationDto(readiness, evaluation);
    }
}
