using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Orders.GetById;

public sealed record GetDiagnosticOrderByIdQuery(Guid OrderId) : IRequest<Result<DiagnosticOrderDetailDto>>;

internal sealed class GetDiagnosticOrderByIdQueryHandler(
    IDiagnosticOrderRepository orderRepository,
    IExamCaseClinicalGateway clinicalGateway,
    IPractitionerLookup practitionerLookup)
    : IRequestHandler<GetDiagnosticOrderByIdQuery, Result<DiagnosticOrderDetailDto>>
{
    public async Task<Result<DiagnosticOrderDetailDto>> Handle(
        GetDiagnosticOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdWithServiceAsync(request.OrderId, cancellationToken);
        if (order is null || order.DiagnosticService is null)
        {
            return Error.NotFound(
                "Diagnostics.OrderNotFound",
                $"Không tìm thấy phiếu cận lâm sàng '{request.OrderId}'.");
        }

        var caseSnapshot = await clinicalGateway.GetCaseSnapshotAsync(order.ExamCaseId, cancellationToken);
        if (caseSnapshot is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{order.ExamCaseId}' liên kết với phiếu CLS.");
        }

        var resultedBy = order.ResultedBy.HasValue
            ? await practitionerLookup.GetByIdAsync(order.ResultedBy.Value, cancellationToken)
            : null;

        return DiagnosticOrderMapper.ToDetailDto(order, order.DiagnosticService, caseSnapshot, resultedBy);
    }
}
