using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Orders.GetQueue;

public sealed record GetDiagnosticOrdersQueueQuery(
    string? Category = null,
    string? Status = null,
    Guid? ExamCaseId = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<DiagnosticOrderQueueItemDto>>>;

internal sealed class GetDiagnosticOrdersQueueQueryHandler(
    IDiagnosticOrderRepository orderRepository,
    IExamCaseClinicalGateway clinicalGateway,
    IPractitionerLookup practitionerLookup)
    : IRequestHandler<GetDiagnosticOrdersQueueQuery, Result<IReadOnlyList<DiagnosticOrderQueueItemDto>>>
{
    public async Task<Result<IReadOnlyList<DiagnosticOrderQueueItemDto>>> Handle(
        GetDiagnosticOrdersQueueQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto> cases;
        if (request.ExamCaseId.HasValue)
        {
            var single = await clinicalGateway.GetCaseSnapshotAsync(request.ExamCaseId.Value, cancellationToken);
            if (single is null)
            {
                return Error.NotFound(
                    "ExamCase.NotFound",
                    $"Không tìm thấy hồ sơ khám '{request.ExamCaseId.Value}'.");
            }

            cases = new Dictionary<Guid, ExamCaseClinicalSnapshotDto> { [single.ExamCaseId] = single };
        }
        else
        {
            cases = await clinicalGateway.GetActiveQueueCasesAsync(request.Search, cancellationToken);
        }

        if (cases.Count == 0)
        {
            return Result.Success<IReadOnlyList<DiagnosticOrderQueueItemDto>>([]);
        }

        var orders = await orderRepository.ListQueueAsync(
            cases.Keys.ToArray(),
            request.Category,
            request.Status,
            cancellationToken);

        var practitionerIds = orders
            .Where(o => o.ResultedBy.HasValue)
            .Select(o => o.ResultedBy!.Value)
            .Distinct()
            .ToArray();

        var practitioners = await practitionerLookup.GetByIdsAsync(practitionerIds, cancellationToken);

        var items = orders
            .Where(o => cases.ContainsKey(o.ExamCaseId))
            .Select(o =>
            {
                var c = cases[o.ExamCaseId];
                PractitionerLookupDto? prac = null;
                if (o.ResultedBy.HasValue)
                {
                    practitioners.TryGetValue(o.ResultedBy.Value, out prac);
                }

                return new DiagnosticOrderQueueItemDto(
                    o.Id,
                    o.ExamCaseId,
                    c.CaseCode,
                    c.Status,
                    c.PatientId,
                    c.PatientFullName,
                    c.CitizenId,
                    c.DateOfBirth,
                    c.Gender,
                    o.OrderedFromStationId,
                    o.DiagnosticServiceId,
                    o.DiagnosticService?.ServiceCode ?? string.Empty,
                    o.DiagnosticService?.Category ?? string.Empty,
                    o.DiagnosticService?.ResultDataType ?? string.Empty,
                    o.ServiceNameSnapshot,
                    o.PriceSnapshot,
                    o.UnitSnapshot,
                    o.RefRangeSnapshot,
                    o.OrderSource,
                    o.IsRequired,
                    o.Status,
                    o.ResultNumeric,
                    o.ResultText,
                    o.AbnormalFlag,
                    o.OrderedAt,
                    o.ResultedBy,
                    prac?.FullName,
                    o.ResultedAt,
                    o.RowVersion);
            })
            .ToList();

        return Result.Success<IReadOnlyList<DiagnosticOrderQueueItemDto>>(items);
    }
}
