using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.AddServicePackageItem;

internal sealed class AddServicePackageItemCommandHandler(
    IServicePackageRepository packageRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticServiceLookup diagnosticServiceLookup)
    : IRequestHandler<AddServicePackageItemCommand, Result<ServicePackageItemDto>>
{
    public async Task<Result<ServicePackageItemDto>> Handle(
        AddServicePackageItemCommand request,
        CancellationToken cancellationToken)
    {
        if (!AddServicePackageItemCommandValidator.IsValidXor(request))
        {
            return Error.Unprocessable(
                "Catalog.InvalidPackageItemXor",
                "Hạng mục gói khám vi phạm quy tắc XOR: CLINICAL_SPECIALTY chỉ nhận specialtyId (diagnosticServiceId = null); DIAGNOSTIC_SERVICE chỉ nhận diagnosticServiceId (specialtyId = null).");
        }

        if (request.ItemPriceSnapshot.HasValue && request.ItemPriceSnapshot.Value < 0m)
        {
            return Error.Validation(
                "Catalog.NegativeItemPriceSnapshot",
                "Đơn giá chụp trong gói khám không được âm.");
        }

        var applicableGender = request.ApplicableGender.Trim().ToUpperInvariant();
        if (!ApplicableGenders.AllValues.Contains(applicableGender))
        {
            return Error.Validation(
                "Catalog.InvalidApplicableGender",
                "Giới tính áp dụng phải thuộc ALL, MALE hoặc FEMALE.");
        }

        var package = await packageRepository.GetByIdWithDetailsAsync(
            request.ServicePackageId,
            cancellationToken);

        if (package is null)
        {
            return Error.NotFound(
                "Catalog.ServicePackageNotFound",
                "Không tìm thấy gói khám dịch vụ.");
        }

        var itemType = request.ItemType.Trim().ToUpperInvariant();
        decimal resolvedPriceSnapshot;
        Dictionary<Guid, SpecialtyLookupDto>? specialtyMap = null;
        Dictionary<Guid, DiagnosticServiceLookupDto>? diagnosticMap = null;

        if (itemType == ServicePackageItemTypes.ClinicalSpecialty)
        {
            var specialtyId = request.SpecialtyId!.Value;
            var specialty = await specialtyLookup.GetByIdAsync(specialtyId, cancellationToken);
            if (specialty is null)
            {
                return Error.NotFound(
                    "Catalog.SpecialtyNotFound",
                    "Không tìm thấy chuyên khoa được chọn.");
            }

            if (!specialty.IsLeaf)
            {
                return Error.Unprocessable(
                    "Catalog.SpecialtyNotLeaf",
                    $"Chuyên khoa '{specialty.Name}' là nhóm chuyên khoa cha, chỉ được phép gắn chuyên khoa lá vào gói khám.");
            }

            if (!specialty.IsActive)
            {
                return Error.Unprocessable(
                    "Catalog.SpecialtyInactive",
                    $"Chuyên khoa '{specialty.Name}' hiện đang ngừng hoạt động.");
            }

            if (await packageRepository.HasSpecialtyItemAsync(request.ServicePackageId, specialtyId, cancellationToken))
            {
                return Error.Conflict(
                    "Catalog.DuplicatePackageSpecialty",
                    $"Chuyên khoa '{specialty.Name}' đã tồn tại trong gói khám này.");
            }

            resolvedPriceSnapshot = request.ItemPriceSnapshot ?? specialty.DefaultPrice;
            specialtyMap = new Dictionary<Guid, SpecialtyLookupDto> { [specialty.Id] = specialty };
        }
        else
        {
            var diagnosticServiceId = request.DiagnosticServiceId!.Value;
            var diagnosticService = await diagnosticServiceLookup.GetByIdAsync(diagnosticServiceId, cancellationToken);
            if (diagnosticService is null)
            {
                return Error.NotFound(
                    "Catalog.DiagnosticServiceNotFound",
                    "Không tìm thấy dịch vụ cận lâm sàng được chọn.");
            }

            if (!diagnosticService.IsActive)
            {
                return Error.Unprocessable(
                    "Catalog.DiagnosticServiceInactive",
                    $"Dịch vụ cận lâm sàng '{diagnosticService.ServiceName}' hiện đang ngừng hoạt động.");
            }

            if (await packageRepository.HasDiagnosticServiceItemAsync(
                    request.ServicePackageId,
                    diagnosticServiceId,
                    cancellationToken))
            {
                return Error.Conflict(
                    "Catalog.DuplicatePackageDiagnosticService",
                    $"Dịch vụ cận lâm sàng '{diagnosticService.ServiceName}' đã tồn tại trong gói khám này.");
            }

            resolvedPriceSnapshot = request.ItemPriceSnapshot ?? diagnosticService.DefaultPrice;
            diagnosticMap = new Dictionary<Guid, DiagnosticServiceLookupDto>
            {
                [diagnosticService.Id] = diagnosticService
            };
        }

        var item = new ServicePackageItem
        {
            Id = Guid.NewGuid(),
            ServicePackageId = request.ServicePackageId,
            ItemType = itemType,
            SpecialtyId = itemType == ServicePackageItemTypes.ClinicalSpecialty ? request.SpecialtyId : null,
            DiagnosticServiceId = itemType == ServicePackageItemTypes.DiagnosticService ? request.DiagnosticServiceId : null,
            IsRequired = request.IsRequired,
            AllowExemption = request.AllowExemption,
            ApplicableGender = applicableGender,
            ItemPriceSnapshot = resolvedPriceSnapshot
        };

        packageRepository.AddItem(item);
        await packageRepository.SaveChangesAsync(cancellationToken);

        return ServicePackageItemDto.FromEntity(item, specialtyMap, diagnosticMap);
    }
}
