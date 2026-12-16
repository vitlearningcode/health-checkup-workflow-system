using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.CreateTemplate;

public sealed record CreateTemplateCommand(
    string FormCode,
    short? VersionNo,
    string Title,
    string LegalBasis,
    short MinAgeYears,
    short? MaxAgeYears,
    string ConclusionMode,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo) : IRequest<Result<ExamTemplateDetailDto>>;
