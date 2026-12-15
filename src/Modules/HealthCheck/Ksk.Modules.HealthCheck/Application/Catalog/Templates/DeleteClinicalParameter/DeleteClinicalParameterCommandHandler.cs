using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.DeleteClinicalParameter;

internal sealed class DeleteClinicalParameterCommandHandler(IExamTemplateRepository templateRepository)
    : IRequestHandler<DeleteClinicalParameterCommand, Result>
{
    public async Task<Result> Handle(
        DeleteClinicalParameterCommand request,
        CancellationToken cancellationToken)
    {
        var template = await templateRepository.GetByIdAsync(request.TemplateVersionId, cancellationToken);
        if (template is null)
        {
            return Error.NotFound(
                "Catalog.TemplateNotFound",
                "Không tìm thấy phiên bản biểu mẫu khám sức khỏe.");
        }

        if (template.Status != TemplateStatuses.Draft)
        {
            return Error.Unprocessable(
                "Catalog.TemplateNotDraft",
                $"Không thể xóa tham số lâm sàng khi biểu mẫu đang ở trạng thái '{template.Status}'. Chỉ biểu mẫu ở trạng thái 'DRAFT' mới được phép chỉnh sửa.");
        }

        var parameter = await templateRepository.GetParameterByIdAsync(
            request.TemplateVersionId,
            request.ParameterId,
            cancellationToken);

        if (parameter is null)
        {
            return Error.NotFound(
                "Catalog.ClinicalParameterNotFound",
                "Không tìm thấy tham số lâm sàng trong biểu mẫu này.");
        }

        templateRepository.RemoveParameter(parameter);
        await templateRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
