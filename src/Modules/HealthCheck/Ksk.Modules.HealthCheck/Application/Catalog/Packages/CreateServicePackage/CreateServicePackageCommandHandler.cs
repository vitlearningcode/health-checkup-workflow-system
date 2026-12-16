using Ksk.Modules.HealthCheck.Application.Catalog.Packages.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Packages.CreateServicePackage;

internal sealed class CreateServicePackageCommandHandler(
    IServicePackageRepository packageRepository,
    IExamTemplateRepository templateRepository)
    : IRequestHandler<CreateServicePackageCommand, Result<ServicePackageDto>>
{
    public async Task<Result<ServicePackageDto>> Handle(
        CreateServicePackageCommand request,
        CancellationToken cancellationToken)
    {
        var template = await templateRepository.GetByIdAsync(request.TemplateVersionId, cancellationToken);
        if (template is null)
        {
            return Error.NotFound(
                "Catalog.TemplateNotFound",
                "Không tìm thấy phiên bản biểu mẫu khám được chọn cho gói khám.");
        }

        var packageCode = request.PackageCode.Trim().ToUpperInvariant();
        if (await packageRepository.ExistsByCodeAsync(packageCode, null, cancellationToken))
        {
            return Error.Conflict(
                "Catalog.PackageCodeAlreadyExists",
                $"Mã gói khám '{packageCode}' đã tồn tại.");
        }

        var package = new ServicePackage
        {
            Id = Guid.NewGuid(),
            PackageCode = packageCode,
            PackageName = request.PackageName.Trim(),
            TemplateVersionId = request.TemplateVersionId,
            TemplateVersion = template,
            PurposeType = request.PurposeType.Trim().ToUpperInvariant(),
            ApplicableGender = request.ApplicableGender.Trim().ToUpperInvariant(),
            BasePrice = request.BasePrice,
            IsActive = request.IsActive
        };

        packageRepository.Add(package);
        await packageRepository.SaveChangesAsync(cancellationToken);

        return ServicePackageDto.FromEntity(package);
    }
}
