using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.CloneTemplate;

public sealed record CloneTemplateCommand(Guid SourceTemplateId)
    : IRequest<Result<ExamTemplateDetailDto>>;
