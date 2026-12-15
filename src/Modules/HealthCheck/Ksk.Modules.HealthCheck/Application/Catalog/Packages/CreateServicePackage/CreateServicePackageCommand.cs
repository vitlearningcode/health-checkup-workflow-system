using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.CreateServicePackage;

public sealed record CreateServicePackageCommand(
    string PackageCode,
    string PackageName,
    Guid TemplateVersionId,
    string PurposeType,
    string ApplicableGender = ApplicableGenders.All,
    decimal BasePrice = 0m,
    bool IsActive = true) : IRequest<Result<ServicePackageDto>>;
