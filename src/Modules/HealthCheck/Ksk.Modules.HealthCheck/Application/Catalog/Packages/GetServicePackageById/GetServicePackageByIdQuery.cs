using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.GetServicePackageById;

public sealed record GetServicePackageByIdQuery(Guid Id)
    : IRequest<Result<ServicePackageDto>>;
