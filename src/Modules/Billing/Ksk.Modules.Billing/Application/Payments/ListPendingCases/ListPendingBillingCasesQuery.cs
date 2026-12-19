using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Billing.Application.Payments.ListPendingCases;

public sealed record ListPendingBillingCasesQuery(string? Search)
    : IRequest<Result<IReadOnlyList<PendingBillingCaseDto>>>;

internal sealed class ListPendingBillingCasesQueryHandler(
    IExamCaseBillingGateway examCaseBillingGateway)
    : IRequestHandler<ListPendingBillingCasesQuery, Result<IReadOnlyList<PendingBillingCaseDto>>>
{
    public async Task<Result<IReadOnlyList<PendingBillingCaseDto>>> Handle(
        ListPendingBillingCasesQuery request,
        CancellationToken cancellationToken)
    {
        var items = await examCaseBillingGateway.ListPendingGatekeepingCasesAsync(
            request.Search,
            cancellationToken);

        return Result.Success(items);
    }
}
