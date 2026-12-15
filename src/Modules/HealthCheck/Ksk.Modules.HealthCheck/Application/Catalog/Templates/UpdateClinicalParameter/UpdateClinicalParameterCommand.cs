using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.UpdateClinicalParameter;

public sealed record UpdateClinicalParameterCommand(
    Guid TemplateVersionId,
    Guid ParameterId,
    Guid SpecialtyId,
    string ParamCode,
    string ParamName,
    string? SubGroup,
    string DataType,
    string? Unit,
    string? EnumOptionsJson,
    decimal? ValidMin,
    decimal? ValidMax,
    decimal? NormalMinMale,
    decimal? NormalMaxMale,
    decimal? NormalMinFemale,
    decimal? NormalMaxFemale,
    bool IsRequired,
    string ApplicableGender,
    short DisplayOrder) : IRequest<Result<ClinicalParameterDefDto>>;
