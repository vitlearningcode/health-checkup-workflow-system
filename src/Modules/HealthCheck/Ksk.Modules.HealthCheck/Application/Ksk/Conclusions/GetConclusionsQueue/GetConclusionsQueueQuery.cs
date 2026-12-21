using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.GetConclusionsQueue;

public sealed record GetConclusionsQueueQuery(
    string? Status = null,
    string? PurposeType = null,
    Guid? CorporateContractId = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<ConclusionQueueItemDto>>>;

internal sealed class GetConclusionsQueueQueryHandler(
    IConclusionRepository conclusionRepository,
    IHealthClassificationRuleEngine ruleEngine,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway)
    : IRequestHandler<GetConclusionsQueueQuery, Result<IReadOnlyList<ConclusionQueueItemDto>>>
{
    public async Task<Result<IReadOnlyList<ConclusionQueueItemDto>>> Handle(
        GetConclusionsQueueQuery request,
        CancellationToken cancellationToken)
    {
        var statuses = ResolveStatuses(request.Status);
        var cases = await conclusionRepository.ListQueueCasesAsync(
            new ConclusionQueueFilter(statuses, request.PurposeType, request.CorporateContractId, request.Search),
            cancellationToken);

        if (cases.Count == 0)
        {
            return Result.Success<IReadOnlyList<ConclusionQueueItemDto>>([]);
        }

        var caseIds = cases.Select(c => c.Id).ToArray();
        var specialtyIds = cases.SelectMany(c => c.Stations).Select(s => s.SpecialtyId).Distinct().ToArray();
        var templateIds = cases.Select(c => c.TemplateVersionId).Distinct().ToArray();

        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var paramsByTemplate = await conclusionRepository.GetTemplateParametersByTemplateIdsAsync(templateIds, cancellationToken);
        var ordersByCase = await diagnosticOrderGateway.GetByExamCaseIdsAsync(caseIds, cancellationToken);

        var items = new List<ConclusionQueueItemDto>(cases.Count);
        foreach (var examCase in cases)
        {
            var paramDefs = paramsByTemplate.TryGetValue(examCase.TemplateVersionId, out var list)
                ? list.ToDictionary(p => p.Id)
                : new Dictionary<Guid, ClinicalParameterDef>();

            var orders = ordersByCase.TryGetValue(examCase.Id, out var orderList)
                ? orderList
                : [];

            var evaluation = ruleEngine.Evaluate(new HealthClassificationContext(
                examCase,
                specialties,
                paramDefs,
                orders));

            var currentVersion = examCase.ConclusionVersions
                .FirstOrDefault(v => v.IsCurrent)
                ?? examCase.ConclusionVersions.OrderByDescending(v => v.VersionNo).FirstOrDefault();

            items.Add(new ConclusionQueueItemDto(
                examCase.Id,
                examCase.CaseCode,
                examCase.PatientId,
                examCase.Patient.FullName,
                examCase.Patient.CitizenId,
                examCase.Patient.DateOfBirth,
                examCase.Patient.Gender,
                examCase.ExamMode,
                examCase.PurposeType,
                examCase.ServicePackage?.PackageName,
                examCase.CorporateContract?.ContractCode,
                examCase.Status,
                currentVersion?.VersionNo ?? 0,
                currentVersion?.FinalClassification,
                evaluation.SuggestedClassification,
                evaluation.IsClassificationApplicable,
                evaluation.AbnormalHighlights.Count,
                examCase.AmendmentHasChanges,
                examCase.PendingAmendmentReason,
                examCase.RegisteredAt,
                examCase.ConcludedAt,
                examCase.RowVersion));
        }

        return Result.Success<IReadOnlyList<ConclusionQueueItemDto>>(items);
    }

    private static IReadOnlyCollection<string> ResolveStatuses(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return [ExamCaseStatuses.ReadyForConclusion, ExamCaseStatuses.Amended];
        }

        var normalized = status.Trim().ToUpperInvariant();
        if (normalized == "ALL")
        {
            return
            [
                ExamCaseStatuses.ReadyForConclusion,
                ExamCaseStatuses.Amended,
                ExamCaseStatuses.ConcludedLocked
            ];
        }

        return normalized
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(ExamCaseStatuses.All.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
