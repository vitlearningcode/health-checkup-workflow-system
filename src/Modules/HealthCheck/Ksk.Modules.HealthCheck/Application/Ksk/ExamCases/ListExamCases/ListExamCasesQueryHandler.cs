using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.ListExamCases;

internal sealed class ListExamCasesQueryHandler(
    IExamCaseRepository examCaseRepository,
    IDiagnosticOrderGateway diagnosticOrderGateway)
    : IRequestHandler<ListExamCasesQuery, Result<IReadOnlyList<ExamCaseListItemDto>>>
{
    public async Task<Result<IReadOnlyList<ExamCaseListItemDto>>> Handle(
        ListExamCasesQuery request,
        CancellationToken cancellationToken)
    {
        var cases = await examCaseRepository.ListAsync(
            new ExamCaseListFilter(
                request.Status,
                request.ExamMode,
                request.PurposeType,
                request.BillingStatus,
                request.CorporateContractId,
                request.Search),
            cancellationToken);

        if (cases.Count == 0)
        {
            return Result.Success<IReadOnlyList<ExamCaseListItemDto>>([]);
        }

        var orderMap = await diagnosticOrderGateway.GetByExamCaseIdsAsync(
            cases.Select(c => c.Id).ToArray(),
            cancellationToken);

        IReadOnlyList<ExamCaseListItemDto> items = cases
            .Select(c => ExamCaseMapper.ToListItemDto(
                c,
                orderMap.TryGetValue(c.Id, out var orders) ? orders : []))
            .ToList();

        return Result.Success(items);
    }
}
