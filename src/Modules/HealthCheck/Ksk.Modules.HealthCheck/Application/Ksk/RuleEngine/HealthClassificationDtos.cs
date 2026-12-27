using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;

public sealed record ClassificationSourceDto(
    string SourceType,
    Guid SourceId,
    string SourceCode,
    string SourceName,
    short Classification,
    string? ConclusionSummary);

public sealed record AbnormalHighlightDto(
    string SourceType,
    string Code,
    string Label,
    string ValueDisplay,
    string AbnormalFlag,
    string? SourceName);

public sealed record HealthClassificationContext(
    ExamCase ExamCase,
    IReadOnlyDictionary<Guid, SpecialtyLookupDto> Specialties,
    IReadOnlyDictionary<Guid, ClinicalParameterDef> ParameterDefs,
    IReadOnlyList<DiagnosticOrderSummaryDto> DiagnosticOrders);

public sealed record HealthClassificationEvaluationDto(
    string StrategyName,
    bool IsClassificationApplicable,
    short? SuggestedClassification,
    string? SkipReason,
    short? PhysicalClassification,
    short? MaxSpecialtyClassification,
    IReadOnlyList<ClassificationSourceDto> DecidingSources,
    IReadOnlyList<AbnormalHighlightDto> AbnormalHighlights);
