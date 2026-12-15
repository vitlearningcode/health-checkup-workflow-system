using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Catalog;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.UpdateServicePackage;

internal sealed class UpdateServicePackageCommandValidator
    : AbstractValidator<UpdateServicePackageCommand>
{
    public UpdateServicePackageCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã định danh gói khám không hợp lệ.");

        RuleFor(x => x.PackageCode)
            .NotEmpty().WithMessage("Mã gói khám (packageCode) không được để trống.")
            .MaximumLength(40).WithMessage("Mã gói khám tối đa 40 ký tự.");

        RuleFor(x => x.PackageName)
            .NotEmpty().WithMessage("Tên gói khám không được để trống.")
            .MaximumLength(200).WithMessage("Tên gói khám tối đa 200 ký tự.");

        RuleFor(x => x.TemplateVersionId)
            .NotEmpty().WithMessage("Phiên bản biểu mẫu khám không được để trống.");

        RuleFor(x => x.PurposeType)
            .NotEmpty().WithMessage("Mục đích khám không được để trống.")
            .Must(p => !string.IsNullOrWhiteSpace(p) && ExamPurposeTypes.All.Contains(p.Trim().ToUpperInvariant()))
            .WithMessage("Mục đích khám không hợp lệ.");

        RuleFor(x => x.ApplicableGender)
            .NotEmpty().WithMessage("Giới tính áp dụng không được để trống.")
            .Must(g => !string.IsNullOrWhiteSpace(g) && ApplicableGenders.AllValues.Contains(g.Trim().ToUpperInvariant()))
            .WithMessage("Giới tính áp dụng phải thuộc ALL, MALE hoặc FEMALE.");

        RuleFor(x => x.BasePrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Giá gói khám không được âm.");
    }
}
