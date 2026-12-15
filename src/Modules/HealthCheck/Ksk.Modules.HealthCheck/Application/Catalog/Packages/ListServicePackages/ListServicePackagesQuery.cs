using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.ListServicePackages;

public sealed record ListServicePackagesQuery(
    string? PurposeType = null,
    string? Gender = null,
    bool? ActiveOnly = null) : IRequest<Result<IReadOnlyList<ServicePackageDto>>>;
