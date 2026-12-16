using FluentValidation;
using Ksk.Modules.Diagnostics.Domain;

namespace Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticService;

internal sealed class UpdateDiagnosticServiceCommandValidator
    : AbstractValidator<UpdateDiagnosticServiceCommand>
{
    public UpdateDiagnosticServiceCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã định danh dịch vụ cận lâm sàng không hợp lệ.");

        RuleFor(x => x.ServiceCode)
            .NotEmpty().WithMessage("Mã dịch vụ cận lâm sàng không được để trống.")
            .MaximumLength(40).WithMessage("Mã dịch vụ cận lâm sàng tối đa 40 ký tự.");

        RuleFor(x => x.ServiceName)
            .NotEmpty().WithMessage("Tên dịch vụ cận lâm sàng không được để trống.")
            .MaximumLength(200).WithMessage("Tên dịch vụ cận lâm sàng tối đa 200 ký tự.");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Nhóm cận lâm sàng không được để trống.")
            .Must(cat => !string.IsNullOrWhiteSpace(cat) && DiagnosticCategories.All.Contains(cat.Trim().ToUpperInvariant()))
            .WithMessage("Nhóm cận lâm sàng phải thuộc HEMATOLOGY, BIOCHEMISTRY, URINALYSIS hoặc IMAGING.");

        RuleFor(x => x.ResultDataType)
            .NotEmpty().WithMessage("Kiểu dữ liệu kết quả không được để trống.")
            .Must(dt => !string.IsNullOrWhiteSpace(dt) && DiagnosticResultDataTypes.All.Contains(dt.Trim().ToUpperInvariant()))
            .WithMessage("Kiểu dữ liệu kết quả phải thuộc NUMERIC, TEXT, ENUM hoặc PANEL_JSON.");

        RuleFor(x => x.Unit)
            .MaximumLength(30).WithMessage("Đơn vị đo tối đa 30 ký tự.");

        RuleFor(x => x.RefTextNormal)
            .MaximumLength(120).WithMessage("Mô tả khoảng tham chiếu bình thường tối đa 120 ký tự.");

        RuleFor(x => x.DefaultPrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Đơn giá mặc định không được âm.");

        RuleFor(x => x.RefMaxMale)
            .Must((cmd, maxMale) => !cmd.RefMinMale.HasValue || !maxMale.HasValue || maxMale.Value >= cmd.RefMinMale.Value)
            .WithMessage("Ngưỡng tham chiếu tối đa (Nam) phải lớn hơn hoặc bằng ngưỡng tối thiểu (Nam).");

        RuleFor(x => x.RefMaxFemale)
            .Must((cmd, maxFemale) => !cmd.RefMinFemale.HasValue || !maxFemale.HasValue || maxFemale.Value >= cmd.RefMinFemale.Value)
            .WithMessage("Ngưỡng tham chiếu tối đa (Nữ) phải lớn hơn hoặc bằng ngưỡng tối thiểu (Nữ).");
    }
}
