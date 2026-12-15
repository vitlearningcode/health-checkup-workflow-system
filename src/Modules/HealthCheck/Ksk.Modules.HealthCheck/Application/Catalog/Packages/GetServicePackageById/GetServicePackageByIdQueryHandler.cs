using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.GetServicePackageById;

internal sealed class GetServicePackageByIdQueryHandler(
    IServicePackageRepository packageRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticServiceLookup diagnosticServiceLookup)
    : IRequestHandler<GetServicePackageByIdQuery, Result<ServicePackageDto>>
{
    public async Task<Result<ServicePackageDto>> Handle(
        GetServicePackageByIdQuery request,
        CancellationToken cancellationToken)
    {
        var package = await packageRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (package is null)
        {
            return Error.NotFound(
                "Catalog.ServicePackageNotFound",
                "Không tìm thấy gói khám dịch vụ.");
        }

        var specialtyIds = package.Items
            .Where(i => i.SpecialtyId.HasValue)
            .Select(i => i.SpecialtyId!.Value)
            .Distinct()
            .ToArray();

        var diagnosticIds = package.Items
            .Where(i => i.DiagnosticServiceId.HasValue)
            .Select(i => i.DiagnosticServiceId!.Value)
            .Distinct()
            .ToArray();

        var specialtyMap = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var diagnosticMap = await diagnosticServiceLookup.GetByIdsAsync(diagnosticIds, cancellationToken);

        return ServicePackageDto.FromEntity(package, specialtyMap, diagnosticMap);
    }
}
