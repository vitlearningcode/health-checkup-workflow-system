using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.ListServicePackages;

internal sealed class ListServicePackagesQueryHandler(
    IServicePackageRepository packageRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticServiceLookup diagnosticServiceLookup)
    : IRequestHandler<ListServicePackagesQuery, Result<IReadOnlyList<ServicePackageDto>>>
{
    public async Task<Result<IReadOnlyList<ServicePackageDto>>> Handle(
        ListServicePackagesQuery request,
        CancellationToken cancellationToken)
    {
        var packages = await packageRepository.ListWithDetailsAsync(
            request.PurposeType,
            request.Gender,
            request.ActiveOnly,
            cancellationToken);

        var allItems = packages.SelectMany(p => p.Items).ToList();

        var specialtyIds = allItems
            .Where(i => i.SpecialtyId.HasValue)
            .Select(i => i.SpecialtyId!.Value)
            .Distinct()
            .ToArray();

        var diagnosticIds = allItems
            .Where(i => i.DiagnosticServiceId.HasValue)
            .Select(i => i.DiagnosticServiceId!.Value)
            .Distinct()
            .ToArray();

        var specialtyMap = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var diagnosticMap = await diagnosticServiceLookup.GetByIdsAsync(diagnosticIds, cancellationToken);

        IReadOnlyList<ServicePackageDto> dtos = packages
            .Select(p => ServicePackageDto.FromEntity(p, specialtyMap, diagnosticMap))
            .ToList();

        return Result.Success(dtos);
    }
}
