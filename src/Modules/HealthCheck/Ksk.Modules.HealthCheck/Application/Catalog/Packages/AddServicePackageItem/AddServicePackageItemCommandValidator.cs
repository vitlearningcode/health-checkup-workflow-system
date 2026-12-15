using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Catalog;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.AddServicePackageItem;

internal sealed class AddServicePackageItemCommandValidator
    : AbstractValidator<AddServicePackageItemCommand>
{
    public AddServicePackageItemCommandValidator()
    {
        RuleFor(x => x.ServicePackageId)
            .NotEmpty().WithMessage("Mã gói khám không hợp lệ.");

        RuleFor(x => x.ItemType)
            .NotEmpty().WithMessage("Loại hạng mục gói khám không được để trống.")
            .Must(t => !string.IsNullOrWhiteSpace(t) && ServicePackageItemTypes.All.Contains(t.Trim().ToUpperInvariant()))
            .WithMessage("Loại hạng mục gói khám phải là CLINICAL_SPECIALTY hoặc DIAGNOSTIC_SERVICE.");

        RuleFor(x => x.ApplicableGender)
            .NotEmpty().WithMessage("Giới tính áp dụng không được để trống.")
            .Must(g => !string.IsNullOrWhiteSpace(g) && ApplicableGenders.AllValues.Contains(g.Trim().ToUpperInvariant()))
            .WithMessage("Giới tính áp dụng phải thuộc ALL, MALE hoặc FEMALE.");

        RuleFor(x => x.ItemPriceSnapshot)
            .Must(p => !p.HasValue || p.Value >= 0m)
            .WithMessage("Đơn giá chụp trong gói khám không được âm.");

        RuleFor(x => x)
            .Must(IsValidXor)
            .WithMessage("Hạng mục gói khám vi phạm quy tắc XOR: CLINICAL_SPECIALTY chỉ nhận specialtyId (diagnosticServiceId = null); DIAGNOSTIC_SERVICE chỉ nhận diagnosticServiceId (specialtyId = null).");
    }

    internal static bool IsValidXor(AddServicePackageItemCommand cmd)
    {
        if (string.IsNullOrWhiteSpace(cmd.ItemType))
        {
            return false;
        }

        var itemType = cmd.ItemType.Trim().ToUpperInvariant();
        return itemType switch
        {
            ServicePackageItemTypes.ClinicalSpecialty =>
                cmd.SpecialtyId.HasValue && cmd.SpecialtyId.Value != Guid.Empty && !cmd.DiagnosticServiceId.HasValue,
            ServicePackageItemTypes.DiagnosticService =>
                cmd.DiagnosticServiceId.HasValue && cmd.DiagnosticServiceId.Value != Guid.Empty && !cmd.SpecialtyId.HasValue,
            _ => false
        };
    }
}
