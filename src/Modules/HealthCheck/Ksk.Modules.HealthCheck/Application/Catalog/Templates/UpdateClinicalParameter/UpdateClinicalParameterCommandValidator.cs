using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.UpdateClinicalParameter;

internal sealed class UpdateClinicalParameterCommandValidator
    : AbstractValidator<UpdateClinicalParameterCommand>
{
    public UpdateClinicalParameterCommandValidator()
    {
        RuleFor(x => x.TemplateVersionId)
            .NotEmpty().WithMessage("Mã phiên bản biểu mẫu không hợp lệ.");

        RuleFor(x => x.ParameterId)
            .NotEmpty().WithMessage("Mã định danh tham số lâm sàng không hợp lệ.");

        RuleFor(x => x.SpecialtyId)
            .NotEmpty().WithMessage("Chuyên khoa lá không được để trống.");

        RuleFor(x => x.ParamCode)
            .NotEmpty().WithMessage("Mã tham số lâm sàng (paramCode) không được để trống.")
            .MaximumLength(64).WithMessage("Mã tham số lâm sàng tối đa 64 ký tự.");

        RuleFor(x => x.ParamName)
            .NotEmpty().WithMessage("Tên tham số lâm sàng không được để trống.")
            .MaximumLength(150).WithMessage("Tên tham số lâm sàng tối đa 150 ký tự.");

        RuleFor(x => x.SubGroup)
            .MaximumLength(100).WithMessage("Nhóm con tham số tối đa 100 ký tự.");

        RuleFor(x => x.DataType)
            .NotEmpty().WithMessage("Kiểu dữ liệu tham số không được để trống.")
            .Must(dt => !string.IsNullOrWhiteSpace(dt) && ClinicalParameterDataTypes.All.Contains(dt.Trim().ToUpperInvariant()))
            .WithMessage("Kiểu dữ liệu tham số phải thuộc NUMERIC, TEXT, BOOLEAN hoặc ENUM.");

        RuleFor(x => x.Unit)
            .MaximumLength(30).WithMessage("Đơn vị đo tối đa 30 ký tự.");

        RuleFor(x => x.ApplicableGender)
            .NotEmpty().WithMessage("Giới tính áp dụng không được để trống.")
            .Must(g => !string.IsNullOrWhiteSpace(g) && ApplicableGenders.AllValues.Contains(g.Trim().ToUpperInvariant()))
            .WithMessage("Giới tính áp dụng phải thuộc ALL, MALE hoặc FEMALE.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThan((short)0).WithMessage("Thứ tự hiển thị phải lớn hơn 0.");

        RuleFor(x => x)
            .Custom((cmd, context) =>
            {
                if (string.IsNullOrWhiteSpace(cmd.DataType) ||
                    !ClinicalParameterDataTypes.All.Contains(cmd.DataType.Trim().ToUpperInvariant()))
                {
                    return;
                }

                var error = ClinicalParameterRuleValidator.ValidateTypeAndRanges(
                    cmd.DataType,
                    cmd.EnumOptionsJson,
                    cmd.ValidMin,
                    cmd.ValidMax,
                    cmd.NormalMinMale,
                    cmd.NormalMaxMale,
                    cmd.NormalMinFemale,
                    cmd.NormalMaxFemale);

                if (error is not null)
                {
                    context.AddFailure(error);
                }
            });
    }
}
