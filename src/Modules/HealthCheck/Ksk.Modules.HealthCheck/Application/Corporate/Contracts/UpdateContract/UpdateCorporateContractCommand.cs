using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.CreateContract;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Contracts.UpdateContract;

public sealed record UpdateCorporateContractCommand(
    Guid Id,
    string ContractCode,
    string CompanyName,
    string TaxCode,
    string ContactPerson,
    string ContactPhone,
    Guid DefaultPackageMaleId,
    Guid DefaultPackageFemaleId,
    int ExpectedHeadcount,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status) : IRequest<Result<CorporateContractDto>>;

internal sealed class UpdateCorporateContractCommandValidator
    : AbstractValidator<UpdateCorporateContractCommand>
{
    public UpdateCorporateContractCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ContractCode).NotEmpty().MaximumLength(40);
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.TaxCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ContactPerson).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ContactPhone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.DefaultPackageMaleId).NotEmpty();
        RuleFor(x => x.DefaultPackageFemaleId).NotEmpty();
        RuleFor(x => x.ExpectedHeadcount).GreaterThan(0);
        RuleFor(x => x)
            .Must(x => x.EndDate >= x.StartDate)
            .WithName(nameof(UpdateCorporateContractCommand.EndDate))
            .WithMessage("Ngày kết thúc hợp đồng phải lớn hơn hoặc bằng ngày bắt đầu.");
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => CorporateContractStatuses.All.Contains(s.Trim().ToUpperInvariant()))
            .WithMessage("Trạng thái hợp đồng chỉ chấp nhận DRAFT, ACTIVE, COMPLETED hoặc CANCELLED.");
    }
}

internal sealed class UpdateCorporateContractCommandHandler(
    ICorporateContractRepository contractRepository,
    IServicePackageRepository packageRepository)
    : IRequestHandler<UpdateCorporateContractCommand, Result<CorporateContractDto>>
{
    public async Task<Result<CorporateContractDto>> Handle(
        UpdateCorporateContractCommand request,
        CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdWithPackagesAsync(request.Id, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound(
                "CorporateContract.NotFound",
                $"Không tìm thấy hợp đồng khám đoàn '{request.Id}'.");
        }

        var code = request.ContractCode.Trim().ToUpperInvariant();
        if (await contractRepository.ExistsByCodeAsync(code, contract.Id, cancellationToken))
        {
            return Error.Conflict(
                "CorporateContract.DuplicateCode",
                $"Mã hợp đồng '{code}' đã tồn tại trong hệ thống.");
        }

        var malePkgResult = await CreateCorporateContractCommandHandler.ValidatePackageAsync(
            packageRepository,
            request.DefaultPackageMaleId,
            "MALE",
            "Nam",
            cancellationToken);
        if (malePkgResult.IsFailure)
        {
            return malePkgResult.Error;
        }

        var femalePkgResult = await CreateCorporateContractCommandHandler.ValidatePackageAsync(
            packageRepository,
            request.DefaultPackageFemaleId,
            "FEMALE",
            "Nữ",
            cancellationToken);
        if (femalePkgResult.IsFailure)
        {
            return femalePkgResult.Error;
        }

        contract.ContractCode = code;
        contract.CompanyName = request.CompanyName.Trim();
        contract.TaxCode = request.TaxCode.Trim();
        contract.ContactPerson = request.ContactPerson.Trim();
        contract.ContactPhone = request.ContactPhone.Trim();
        contract.DefaultPackageMaleId = malePkgResult.Value.Id;
        contract.DefaultPackageFemaleId = femalePkgResult.Value.Id;
        contract.DefaultPackageMale = malePkgResult.Value;
        contract.DefaultPackageFemale = femalePkgResult.Value;
        contract.ExpectedHeadcount = request.ExpectedHeadcount;
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        contract.Status = request.Status.Trim().ToUpperInvariant();
        contract.RowVersion++;

        await contractRepository.SaveChangesAsync(cancellationToken);

        return CorporateMapper.ToDto(contract);
    }
}
