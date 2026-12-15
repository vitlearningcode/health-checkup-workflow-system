using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.CloneTemplate;

internal sealed class CloneTemplateCommandHandler(
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup)
    : IRequestHandler<CloneTemplateCommand, Result<ExamTemplateDetailDto>>
{
    public async Task<Result<ExamTemplateDetailDto>> Handle(
        CloneTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var source = await templateRepository.GetByIdWithParametersAsync(
            request.SourceTemplateId,
            cancellationToken);

        if (source is null)
        {
            return Error.NotFound(
                "Catalog.TemplateNotFound",
                "Không tìm thấy phiên bản biểu mẫu nguồn để nhân bản.");
        }

        var maxVersionNo = await templateRepository.GetMaxVersionNoAsync(source.FormCode, cancellationToken);
        var nextVersionNo = (short)(Math.Max(maxVersionNo, source.VersionNo) + 1);

        var clonedId = Guid.NewGuid();
        var cloned = new ExamTemplateVersion
        {
            Id = clonedId,
            FormCode = source.FormCode,
            VersionNo = nextVersionNo,
            Title = source.Title,
            LegalBasis = source.LegalBasis,
            MinAgeYears = source.MinAgeYears,
            MaxAgeYears = source.MaxAgeYears,
            ConclusionMode = source.ConclusionMode,
            EffectiveFrom = source.EffectiveFrom,
            EffectiveTo = source.EffectiveTo,
            Status = TemplateStatuses.Draft,
            Parameters = source.Parameters
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.ParamCode)
                .Select(p => new ClinicalParameterDef
                {
                    Id = Guid.NewGuid(),
                    TemplateVersionId = clonedId,
                    SpecialtyId = p.SpecialtyId,
                    ParamCode = p.ParamCode,
                    ParamName = p.ParamName,
                    SubGroup = p.SubGroup,
                    DataType = p.DataType,
                    Unit = p.Unit,
                    EnumOptionsJson = p.EnumOptionsJson,
                    ValidMin = p.ValidMin,
                    ValidMax = p.ValidMax,
                    NormalMinMale = p.NormalMinMale,
                    NormalMaxMale = p.NormalMaxMale,
                    NormalMinFemale = p.NormalMinFemale,
                    NormalMaxFemale = p.NormalMaxFemale,
                    IsRequired = p.IsRequired,
                    ApplicableGender = p.ApplicableGender,
                    DisplayOrder = p.DisplayOrder
                })
                .ToList()
        };

        await templateRepository.ExecuteInTransactionAsync(async ct =>
        {
            templateRepository.Add(cloned);
            await templateRepository.SaveChangesAsync(ct);
        }, cancellationToken);

        var specialtyIds = cloned.Parameters
            .Select(p => p.SpecialtyId)
            .Distinct()
            .ToArray();

        var specialtyMap = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);

        return ExamTemplateDetailDto.FromEntity(cloned, specialtyMap);
    }
}
