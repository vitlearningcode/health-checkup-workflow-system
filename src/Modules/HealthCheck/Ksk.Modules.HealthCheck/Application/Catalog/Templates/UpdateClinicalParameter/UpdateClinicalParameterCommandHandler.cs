using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.UpdateClinicalParameter;

internal sealed class UpdateClinicalParameterCommandHandler(
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup)
    : IRequestHandler<UpdateClinicalParameterCommand, Result<ClinicalParameterDefDto>>
{
    public async Task<Result<ClinicalParameterDefDto>> Handle(
        UpdateClinicalParameterCommand request,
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
                $"Không thể cập nhật tham số lâm sàng khi biểu mẫu đang ở trạng thái '{template.Status}'. Chỉ biểu mẫu ở trạng thái 'DRAFT' mới được phép chỉnh sửa.");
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

        var dataType = request.DataType.Trim().ToUpperInvariant();
        if (!ClinicalParameterDataTypes.All.Contains(dataType))
        {
            return Error.Validation(
                "Catalog.InvalidParameterDataType",
                "Kiểu dữ liệu tham số phải thuộc NUMERIC, TEXT, BOOLEAN hoặc ENUM.");
        }

        var ruleError = ClinicalParameterRuleValidator.ValidateTypeAndRanges(
            dataType,
            request.EnumOptionsJson,
            request.ValidMin,
            request.ValidMax,
            request.NormalMinMale,
            request.NormalMaxMale,
            request.NormalMinFemale,
            request.NormalMaxFemale);

        if (ruleError is not null)
        {
            return Error.Validation("Catalog.InvalidParameterConstraints", ruleError);
        }

        var specialty = await specialtyLookup.GetByIdAsync(request.SpecialtyId, cancellationToken);
        if (specialty is null)
        {
            return Error.NotFound(
                "Catalog.SpecialtyNotFound",
                "Không tìm thấy chuyên khoa được chỉ định.");
        }

        if (!specialty.IsLeaf)
        {
            return Error.Unprocessable(
                "Catalog.SpecialtyNotLeaf",
                $"Chuyên khoa '{specialty.Name}' là nhóm chuyên khoa cha, chỉ được gắn tham số lâm sàng cho chuyên khoa lá.");
        }

        if (!specialty.IsActive)
        {
            return Error.Unprocessable(
                "Catalog.SpecialtyInactive",
                $"Chuyên khoa '{specialty.Name}' hiện đang ngừng hoạt động.");
        }

        var paramCode = request.ParamCode.Trim().ToUpperInvariant();
        if (await templateRepository.ParamCodeExistsAsync(
                request.TemplateVersionId,
                paramCode,
                request.ParameterId,
                cancellationToken))
        {
            return Error.Conflict(
                "Catalog.ParamCodeAlreadyExists",
                $"Mã tham số '{paramCode}' đã tồn tại trong phiên bản biểu mẫu này.");
        }

        parameter.SpecialtyId = request.SpecialtyId;
        parameter.ParamCode = paramCode;
        parameter.ParamName = request.ParamName.Trim();
        parameter.SubGroup = string.IsNullOrWhiteSpace(request.SubGroup) ? null : request.SubGroup.Trim();
        parameter.DataType = dataType;
        parameter.Unit = string.IsNullOrWhiteSpace(request.Unit) ? null : request.Unit.Trim();
        parameter.EnumOptionsJson = dataType == ClinicalParameterDataTypes.Enum ? request.EnumOptionsJson!.Trim() : null;
        parameter.ValidMin = request.ValidMin;
        parameter.ValidMax = request.ValidMax;
        parameter.NormalMinMale = request.NormalMinMale;
        parameter.NormalMaxMale = request.NormalMaxMale;
        parameter.NormalMinFemale = request.NormalMinFemale;
        parameter.NormalMaxFemale = request.NormalMaxFemale;
        parameter.IsRequired = request.IsRequired;
        parameter.ApplicableGender = request.ApplicableGender.Trim().ToUpperInvariant();
        parameter.DisplayOrder = request.DisplayOrder;

        await templateRepository.SaveChangesAsync(cancellationToken);

        return ClinicalParameterDefDto.FromEntity(parameter, specialty);
    }
}
