using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Contracts.CreateContract;

internal sealed class CreateCorporateContractCommandHandler(
    ICorporateContractRepository contractRepository,
    IServicePackageRepository packageRepository,
    IClock clock)
    : IRequestHandler<CreateCorporateContractCommand, Result<CorporateContractDto>>
{
    public async Task<Result<CorporateContractDto>> Handle(
        CreateCorporateContractCommand request,
        CancellationToken cancellationToken)
    {
        var code = request.ContractCode.Trim().ToUpperInvariant();
        if (await contractRepository.ExistsByCodeAsync(code, null, cancellationToken))
        {
            return Error.Conflict(
                "CorporateContract.DuplicateCode",
                $"Mã hợp đồng '{code}' đã tồn tại trong hệ thống.");
        }

        var malePkgResult = await ValidatePackageAsync(
            packageRepository,
            request.DefaultPackageMaleId,
            ApplicableGenders.Male,
            "Nam",
            cancellationToken);
        if (malePkgResult.IsFailure)
        {
            return malePkgResult.Error;
        }

        var femalePkgResult = await ValidatePackageAsync(
            packageRepository,
            request.DefaultPackageFemaleId,
            ApplicableGenders.Female,
            "Nữ",
            cancellationToken);
        if (femalePkgResult.IsFailure)
        {
            return femalePkgResult.Error;
        }

        var contract = new CorporateContract
        {
            Id = Guid.NewGuid(),
            ContractCode = code,
            CompanyName = request.CompanyName.Trim(),
            TaxCode = request.TaxCode.Trim(),
            ContactPerson = request.ContactPerson.Trim(),
            ContactPhone = request.ContactPhone.Trim(),
            DefaultPackageMaleId = malePkgResult.Value.Id,
            DefaultPackageFemaleId = femalePkgResult.Value.Id,
            ExpectedHeadcount = request.ExpectedHeadcount,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = request.Status.Trim().ToUpperInvariant(),
            RowVersion = 1,
            CreatedAt = clock.UtcNow,
            DefaultPackageMale = malePkgResult.Value,
            DefaultPackageFemale = femalePkgResult.Value
        };

        contractRepository.Add(contract);
        await contractRepository.SaveChangesAsync(cancellationToken);

        return CorporateMapper.ToDto(contract);
    }

    internal static async Task<Result<ServicePackage>> ValidatePackageAsync(
        IServicePackageRepository packageRepository,
        Guid packageId,
        string expectedGender,
        string genderLabel,
        CancellationToken cancellationToken)
    {
        var pkg = await packageRepository.GetByIdWithDetailsAsync(packageId, cancellationToken);
        if (pkg is null)
        {
            return Error.NotFound(
                "Catalog.PackageNotFound",
                $"Không tìm thấy gói khám mặc định cho nhân sự {genderLabel} ('{packageId}').");
        }

        if (!pkg.IsActive)
        {
            return Error.Unprocessable(
                "Catalog.PackageInactive",
                $"Gói khám '{pkg.PackageName}' đang ngừng hoạt động.");
        }

        if (pkg.PurposeType is ExamPurposeTypes.OnDemand or ExamPurposeTypes.Psychiatric)
        {
            return Error.Unprocessable(
                "CorporateContract.InvalidPackagePurpose",
                $"Hợp đồng khám đoàn không sử dụng gói loại '{pkg.PurposeType}' ({pkg.PackageName}).");
        }

        if (pkg.ApplicableGender != ApplicableGenders.All &&
            pkg.ApplicableGender != expectedGender)
        {
            return Error.Unprocessable(
                "CorporateContract.PackageGenderIncompatible",
                $"Gói khám '{pkg.PackageName}' ({pkg.ApplicableGender}) không tương thích cho nhân sự {genderLabel}.");
        }

        if (pkg.TemplateVersion.Status != TemplateStatuses.Active)
        {
            return Error.Unprocessable(
                "CorporateContract.PackageTemplateNotActive",
                $"Biểu mẫu gắn với gói '{pkg.PackageName}' hiện không ở trạng thái ACTIVE.");
        }

        return pkg;
    }
}
