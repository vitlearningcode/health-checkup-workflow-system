using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.RemoveServicePackageItem;

public sealed record RemoveServicePackageItemCommand(
    Guid ServicePackageId,
    Guid ItemId) : IRequest<Result>;
