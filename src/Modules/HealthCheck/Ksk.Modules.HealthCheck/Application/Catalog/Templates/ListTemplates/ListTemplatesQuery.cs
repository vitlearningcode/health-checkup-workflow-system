using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.ListTemplates;

public sealed record ListTemplatesQuery(
    string? FormCode = null,
    string? Status = null) : IRequest<Result<IReadOnlyList<ExamTemplateSummaryDto>>>;
