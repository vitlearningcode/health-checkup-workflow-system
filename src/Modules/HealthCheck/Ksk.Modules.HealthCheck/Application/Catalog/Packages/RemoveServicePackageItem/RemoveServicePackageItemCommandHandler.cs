using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.RemoveServicePackageItem;

internal sealed class RemoveServicePackageItemCommandHandler(IServicePackageRepository packageRepository)
    : IRequestHandler<RemoveServicePackageItemCommand, Result>
{
    public async Task<Result> Handle(
        RemoveServicePackageItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await packageRepository.GetItemByIdAsync(
            request.ServicePackageId,
            request.ItemId,
            cancellationToken);

        if (item is null)
        {
            return Error.NotFound(
                "Catalog.ServicePackageItemNotFound",
                "Không tìm thấy hạng mục trong gói khám dịch vụ.");
        }

        packageRepository.RemoveItem(item);
        await packageRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
