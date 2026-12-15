using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.GetTemplateById;

internal sealed class GetTemplateByIdQueryHandler(
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup)
    : IRequestHandler<GetTemplateByIdQuery, Result<ExamTemplateDetailDto>>
{
    public async Task<Result<ExamTemplateDetailDto>> Handle(
        GetTemplateByIdQuery request,
        CancellationToken cancellationToken)
    {
        var template = await templateRepository.GetByIdWithParametersAsync(request.Id, cancellationToken);
        if (template is null)
        {
            return Error.NotFound(
                "Catalog.TemplateNotFound",
                "Không tìm thấy phiên bản biểu mẫu khám sức khỏe.");
        }

        IEnumerable<ClinicalParameterDef> parameters = template.Parameters;

        if (request.SpecialtyId.HasValue)
        {
            parameters = parameters.Where(p => p.SpecialtyId == request.SpecialtyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Gender))
        {
            var normalizedGender = request.Gender.Trim().ToUpperInvariant();
            if (!ApplicableGenders.AllValues.Contains(normalizedGender))
            {
                return Error.Validation(
                    "Catalog.InvalidGenderFilter",
                    "Tham số lọc giới tính phải là ALL, MALE hoặc FEMALE.");
            }

            parameters = normalizedGender switch
            {
                ApplicableGenders.Male => parameters.Where(p =>
                    p.ApplicableGender is ApplicableGenders.All or ApplicableGenders.Male),
                ApplicableGenders.Female => parameters.Where(p =>
                    p.ApplicableGender is ApplicableGenders.All or ApplicableGenders.Female),
                _ => parameters.Where(p => p.ApplicableGender == ApplicableGenders.All)
            };
        }

        var filteredList = parameters.ToList();
        var specialtyIds = filteredList
            .Select(p => p.SpecialtyId)
            .Distinct()
            .ToArray();

        var specialtyMap = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);

        return ExamTemplateDetailDto.FromEntity(template, specialtyMap, filteredList);
    }
}
