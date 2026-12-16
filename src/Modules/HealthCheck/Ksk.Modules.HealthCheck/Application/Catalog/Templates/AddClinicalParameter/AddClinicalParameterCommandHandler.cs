using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.AddClinicalParameter;

internal sealed class AddClinicalParameterCommandHandler(
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup)
    : IRequestHandler<AddClinicalParameterCommand, Result<ClinicalParameterDefDto>>
{
    public async Task<Result<ClinicalParameterDefDto>> Handle(
        AddClinicalParameterCommand request,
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
                $"Không thể thêm tham số lâm sàng khi biểu mẫu đang ở trạng thái '{template.Status}'. Chỉ biểu mẫu ở trạng thái 'DRAFT' mới được phép chỉnh sửa.");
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
        if (await templateRepository.ParamCodeExistsAsync(request.TemplateVersionId, paramCode, null, cancellationToken))
        {
            return Error.Conflict(
                "Catalog.ParamCodeAlreadyExists",
                $"Mã tham số '{paramCode}' đã tồn tại trong phiên bản biểu mẫu này.");
        }

        var parameter = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = request.TemplateVersionId,
            SpecialtyId = request.SpecialtyId,
            ParamCode = paramCode,
            ParamName = request.ParamName.Trim(),
            SubGroup = string.IsNullOrWhiteSpace(request.SubGroup) ? null : request.SubGroup.Trim(),
            DataType = dataType,
            Unit = string.IsNullOrWhiteSpace(request.Unit) ? null : request.Unit.Trim(),
            EnumOptionsJson = dataType == ClinicalParameterDataTypes.Enum ? request.EnumOptionsJson!.Trim() : null,
            ValidMin = request.ValidMin,
            ValidMax = request.ValidMax,
            NormalMinMale = request.NormalMinMale,
            NormalMaxMale = request.NormalMaxMale,
            NormalMinFemale = request.NormalMinFemale,
            NormalMaxFemale = request.NormalMaxFemale,
            IsRequired = request.IsRequired,
            ApplicableGender = request.ApplicableGender.Trim().ToUpperInvariant(),
            DisplayOrder = request.DisplayOrder
        };

        templateRepository.AddParameter(parameter);
        await templateRepository.SaveChangesAsync(cancellationToken);

        return ClinicalParameterDefDto.FromEntity(parameter, specialty);
    }
}
