using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Contracts.ListContracts;

public sealed record ListCorporateContractsQuery(string? Status, string? Search)
    : IRequest<Result<IReadOnlyList<CorporateContractDto>>>;

internal sealed class ListCorporateContractsQueryHandler(ICorporateContractRepository contractRepository)
    : IRequestHandler<ListCorporateContractsQuery, Result<IReadOnlyList<CorporateContractDto>>>
{
    public async Task<Result<IReadOnlyList<CorporateContractDto>>> Handle(
        ListCorporateContractsQuery request,
        CancellationToken cancellationToken)
    {
        var contracts = await contractRepository.ListAsync(request.Status, request.Search, cancellationToken);
        IReadOnlyList<CorporateContractDto> dtos = contracts.Select(CorporateMapper.ToDto).ToList();
        return Result.Success(dtos);
    }
}
