using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.DeleteClinicalParameter;

public sealed record DeleteClinicalParameterCommand(
    Guid TemplateVersionId,
    Guid ParameterId) : IRequest<Result>;
