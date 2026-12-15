using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.CreateTemplate;

internal sealed class CreateTemplateCommandHandler(IExamTemplateRepository templateRepository)
    : IRequestHandler<CreateTemplateCommand, Result<ExamTemplateDetailDto>>
{
    public async Task<Result<ExamTemplateDetailDto>> Handle(
        CreateTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var formCode = request.FormCode.Trim().ToUpperInvariant();
        short versionNo;

        if (request.VersionNo.HasValue)
        {
            versionNo = request.VersionNo.Value;
            if (await templateRepository.ExistsByFormCodeAndVersionAsync(formCode, versionNo, cancellationToken))
            {
                return Error.Conflict(
                    "Catalog.TemplateVersionAlreadyExists",
                    $"Biểu mẫu '{formCode}' phiên bản v{versionNo} đã tồn tại.");
            }
        }
        else
        {
            var maxVersion = await templateRepository.GetMaxVersionNoAsync(formCode, cancellationToken);
            versionNo = (short)(maxVersion + 1);
        }

        var template = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = formCode,
            VersionNo = versionNo,
            Title = request.Title.Trim(),
            LegalBasis = request.LegalBasis.Trim(),
            MinAgeYears = request.MinAgeYears,
            MaxAgeYears = request.MaxAgeYears,
            ConclusionMode = request.ConclusionMode.Trim().ToUpperInvariant(),
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            Status = TemplateStatuses.Draft
        };

        templateRepository.Add(template);
        await templateRepository.SaveChangesAsync(cancellationToken);

        return ExamTemplateDetailDto.FromEntity(template);
    }
}
