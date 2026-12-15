using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;

public sealed record ServicePackageItemDto(
    Guid Id,
    Guid ServicePackageId,
    string ItemType,
    Guid? SpecialtyId,
    Guid? DiagnosticServiceId,
    string? ItemCode,
    string? ItemName,
    bool IsRequired,
    bool AllowExemption,
    string ApplicableGender,
    decimal ItemPriceSnapshot)
{
    internal static ServicePackageItemDto FromEntity(
        ServicePackageItem item,
        IReadOnlyDictionary<Guid, SpecialtyLookupDto>? specialtyMap = null,
        IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>? diagnosticMap = null)
    {
        string? itemCode = null;
        string? itemName = null;

        if (item.ItemType == ServicePackageItemTypes.ClinicalSpecialty && item.SpecialtyId.HasValue)
        {
            if (specialtyMap is not null && specialtyMap.TryGetValue(item.SpecialtyId.Value, out var spec))
            {
                itemCode = spec.Code;
                itemName = spec.Name;
            }
        }
        else if (item.ItemType == ServicePackageItemTypes.DiagnosticService && item.DiagnosticServiceId.HasValue)
        {
            if (diagnosticMap is not null && diagnosticMap.TryGetValue(item.DiagnosticServiceId.Value, out var diag))
            {
                itemCode = diag.ServiceCode;
                itemName = diag.ServiceName;
            }
        }

        return new ServicePackageItemDto(
            item.Id,
            item.ServicePackageId,
            item.ItemType,
            item.SpecialtyId,
            item.DiagnosticServiceId,
            itemCode,
            itemName,
            item.IsRequired,
            item.AllowExemption,
            item.ApplicableGender,
            item.ItemPriceSnapshot);
    }
}

public sealed record ServicePackageDto(
    Guid Id,
    string PackageCode,
    string PackageName,
    Guid TemplateVersionId,
    string? TemplateFormCode,
    short? TemplateVersionNo,
    string? TemplateTitle,
    string PurposeType,
    string ApplicableGender,
    decimal BasePrice,
    decimal TotalRetailPrice,
    bool IsActive,
    IReadOnlyList<ServicePackageItemDto> Items)
{
    internal static ServicePackageDto FromEntity(
        ServicePackage package,
        IReadOnlyDictionary<Guid, SpecialtyLookupDto>? specialtyMap = null,
        IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>? diagnosticMap = null)
    {
        var itemDtos = package.Items
            .Select(i => ServicePackageItemDto.FromEntity(i, specialtyMap, diagnosticMap))
            .OrderBy(dto => dto.ItemType)
            .ThenBy(dto => dto.ItemCode)
            .ToList();

        var totalRetailPrice = itemDtos.Sum(i => i.ItemPriceSnapshot);

        return new ServicePackageDto(
            package.Id,
            package.PackageCode,
            package.PackageName,
            package.TemplateVersionId,
            package.TemplateVersion?.FormCode,
            package.TemplateVersion?.VersionNo,
            package.TemplateVersion?.Title,
            package.PurposeType,
            package.ApplicableGender,
            package.BasePrice,
            totalRetailPrice,
            package.IsActive,
            itemDtos);
    }
}
