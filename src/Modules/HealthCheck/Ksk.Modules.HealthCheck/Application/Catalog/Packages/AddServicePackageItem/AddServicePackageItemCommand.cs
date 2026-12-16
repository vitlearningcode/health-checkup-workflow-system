using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.AddServicePackageItem;

public sealed record AddServicePackageItemCommand(
    Guid ServicePackageId,
    string ItemType,
    Guid? SpecialtyId,
    Guid? DiagnosticServiceId,
    bool IsRequired = true,
    bool AllowExemption = false,
    string ApplicableGender = ApplicableGenders.All,
    decimal? ItemPriceSnapshot = null) : IRequest<Result<ServicePackageItemDto>>;
