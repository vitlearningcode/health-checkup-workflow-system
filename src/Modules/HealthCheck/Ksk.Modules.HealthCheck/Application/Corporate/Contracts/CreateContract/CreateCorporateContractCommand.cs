using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Contracts.CreateContract;

public sealed record CreateCorporateContractCommand(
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
    string Status = CorporateContractStatuses.Active) : IRequest<Result<CorporateContractDto>>;
