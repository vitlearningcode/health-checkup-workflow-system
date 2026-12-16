using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.ActivateTemplate;

public sealed record ActivateTemplateCommand(Guid TemplateId)
    : IRequest<Result<ExamTemplateDetailDto>>;
