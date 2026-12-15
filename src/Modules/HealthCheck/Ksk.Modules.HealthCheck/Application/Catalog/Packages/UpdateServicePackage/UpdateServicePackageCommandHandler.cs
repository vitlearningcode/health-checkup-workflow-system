using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.UpdateServicePackage;

internal sealed class UpdateServicePackageCommandHandler(
    IServicePackageRepository packageRepository,
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticServiceLookup diagnosticServiceLookup)
    : IRequestHandler<UpdateServicePackageCommand, Result<ServicePackageDto>>
{
    public async Task<Result<ServicePackageDto>> Handle(
        UpdateServicePackageCommand request,
        CancellationToken cancellationToken)
    {
        var package = await packageRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (package is null)
        {
            return Error.NotFound(
                "Catalog.ServicePackageNotFound",
                "Không tìm thấy gói khám dịch vụ.");
        }

        var template = await templateRepository.GetByIdAsync(request.TemplateVersionId, cancellationToken);
        if (template is null)
        {
            return Error.NotFound(
                "Catalog.TemplateNotFound",
                "Không tìm thấy phiên bản biểu mẫu khám được chọn cho gói khám.");
        }

        var packageCode = request.PackageCode.Trim().ToUpperInvariant();
        if (await packageRepository.ExistsByCodeAsync(packageCode, request.Id, cancellationToken))
        {
            return Error.Conflict(
                "Catalog.PackageCodeAlreadyExists",
                $"Mã gói khám '{packageCode}' đã tồn tại.");
        }

        package.PackageCode = packageCode;
        package.PackageName = request.PackageName.Trim();
        package.TemplateVersionId = request.TemplateVersionId;
        package.TemplateVersion = template;
        package.PurposeType = request.PurposeType.Trim().ToUpperInvariant();
        package.ApplicableGender = request.ApplicableGender.Trim().ToUpperInvariant();
        package.BasePrice = request.BasePrice;
        package.IsActive = request.IsActive;

        await packageRepository.SaveChangesAsync(cancellationToken);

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
