using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.GetTemplateById;

public sealed record GetTemplateByIdQuery(
    Guid Id,
    Guid? SpecialtyId = null,
    string? Gender = null) : IRequest<Result<ExamTemplateDetailDto>>;
