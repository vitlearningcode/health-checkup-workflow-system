using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.AddClinicalParameter;

public sealed record AddClinicalParameterCommand(
    Guid TemplateVersionId,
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
    bool IsRequired = true,
    string ApplicableGender = ApplicableGenders.All,
    short DisplayOrder = 1) : IRequest<Result<ClinicalParameterDefDto>>;
