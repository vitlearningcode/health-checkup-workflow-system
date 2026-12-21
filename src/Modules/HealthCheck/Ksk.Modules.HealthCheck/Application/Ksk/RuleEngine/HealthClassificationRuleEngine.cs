using System.Text.Json;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;

namespace Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;

public sealed class HealthClassificationRuleEngine(
    IEnumerable<IHealthClassificationStrategy> strategies) : IHealthClassificationRuleEngine
{
    private readonly IReadOnlyList<IHealthClassificationStrategy> _strategies = strategies.ToList();

    public HealthClassificationEvaluationDto Evaluate(HealthClassificationContext context)
    {
        var strategy = _strategies.FirstOrDefault(s => s.CanHandle(context))
            ?? throw new InvalidOperationException(
                $"No IHealthClassificationStrategy registered for purpose '{context.ExamCase.PurposeType}' and conclusion mode '{context.ExamCase.TemplateVersion?.ConclusionMode}'.");

        return strategy.Evaluate(context);
    }

    public string SerializeSnapshot(HealthClassificationEvaluationDto evaluation) =>
        JsonSerializer.Serialize(new
        {
            strategy = evaluation.StrategyName,
            isClassificationApplicable = evaluation.IsClassificationApplicable,
            suggested = evaluation.SuggestedClassification,
            skipReason = evaluation.SkipReason,
            physicalClassification = evaluation.PhysicalClassification,
            maxSpecialtyClassification = evaluation.MaxSpecialtyClassification,
            decidingSources = evaluation.DecidingSources.Select(d => new
            {
                d.SourceType,
                d.SourceCode,
                d.SourceName,
                d.Classification,
                d.ConclusionSummary
            }),
            abnormalDiagnostics = evaluation.AbnormalHighlights
                .Where(h => h.SourceType == "DIAGNOSTIC_ORDER")
                .Select(h => h.Code)
                .Distinct()
                .ToArray(),
            abnormalHighlights = evaluation.AbnormalHighlights
        }, KskJsonOptions.CamelCase);
}
