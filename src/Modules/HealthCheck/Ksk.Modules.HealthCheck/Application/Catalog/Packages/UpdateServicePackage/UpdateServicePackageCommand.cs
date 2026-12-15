using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.UpdateServicePackage;

public sealed record UpdateServicePackageCommand(
    Guid Id,
    string PackageCode,
    string PackageName,
    Guid TemplateVersionId,
    string PurposeType,
    string ApplicableGender,
    decimal BasePrice,
    bool IsActive) : IRequest<Result<ServicePackageDto>>;
