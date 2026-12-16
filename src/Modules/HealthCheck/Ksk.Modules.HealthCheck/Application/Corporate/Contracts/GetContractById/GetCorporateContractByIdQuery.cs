using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Contracts.GetContractById;

public sealed record GetCorporateContractByIdQuery(Guid Id) : IRequest<Result<CorporateContractDto>>;

internal sealed class GetCorporateContractByIdQueryHandler(ICorporateContractRepository contractRepository)
    : IRequestHandler<GetCorporateContractByIdQuery, Result<CorporateContractDto>>
{
    public async Task<Result<CorporateContractDto>> Handle(
        GetCorporateContractByIdQuery request,
        CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdWithPackagesAsync(request.Id, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound(
                "CorporateContract.NotFound",
                $"Không tìm thấy hợp đồng khám đoàn '{request.Id}'.");
        }

        return CorporateMapper.ToDto(contract);
    }
}
