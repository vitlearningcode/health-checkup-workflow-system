using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.ListTemplates;

internal sealed class ListTemplatesQueryHandler(IExamTemplateRepository templateRepository)
    : IRequestHandler<ListTemplatesQuery, Result<IReadOnlyList<ExamTemplateSummaryDto>>>
{
    public async Task<Result<IReadOnlyList<ExamTemplateSummaryDto>>> Handle(
        ListTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var items = await templateRepository.ListWithParameterCountsAsync(
            request.FormCode,
            request.Status,
            cancellationToken);

        IReadOnlyList<ExamTemplateSummaryDto> dtos = items
            .Select(x => ExamTemplateSummaryDto.FromEntity(x.Template, x.ParameterCount))
            .ToList();

        return Result.Success(dtos);
    }
}
