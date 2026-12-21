using System.Text.Json;
using FluentValidation;
using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Orders.CancelOrder;

public sealed record CancelDiagnosticOrderCommand(
    Guid OrderId,
    string CancelReason,
    int? RowVersion = null) : IRequest<Result<DiagnosticOrderDetailDto>>;

internal sealed class CancelDiagnosticOrderCommandValidator : AbstractValidator<CancelDiagnosticOrderCommand>
{
    public CancelDiagnosticOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("Mã phiếu cận lâm sàng không được để trống.");

        RuleFor(x => x.CancelReason)
            .NotEmpty()
            .MinimumLength(5)
            .WithMessage("Lý do hủy phiếu CLS phải có tối thiểu 5 ký tự.");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .When(x => x.RowVersion.HasValue)
            .WithMessage("rowVersion phải lớn hơn 0.");
    }
}

internal sealed class CancelDiagnosticOrderCommandHandler(
    IDiagnosticOrderRepository orderRepository,
    IExamCaseClinicalGateway clinicalGateway,
    IPractitionerAuthorizer practitionerAuthorizer,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<CancelDiagnosticOrderCommand, Result<DiagnosticOrderDetailDto>>
{
    public async Task<Result<DiagnosticOrderDetailDto>> Handle(
        CancelDiagnosticOrderCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        if (!currentUser.IsInRole(KskRoles.Admin))
        {
            var authResult = await practitionerAuthorizer.AuthorizeActiveLicenseAsync(actorUserId.Value, cancellationToken);
            if (authResult.IsFailure)
            {
                return authResult.Error;
            }
        }

        var order = await orderRepository.GetByIdWithServiceAsync(request.OrderId, cancellationToken);
        if (order is null || order.DiagnosticService is null)
        {
            return Error.NotFound(
                "Diagnostics.OrderNotFound",
                $"Không tìm thấy phiếu cận lâm sàng '{request.OrderId}'.");
        }

        var caseValidation = await clinicalGateway.ValidateCaseForClinicalActionAsync(
            order.ExamCaseId,
            cancellationToken: cancellationToken);

        if (caseValidation.IsFailure)
        {
            return caseValidation.Error;
        }

        var caseSnapshot = caseValidation.Value;
        var beforeSnapshot = JsonSerializer.Serialize(new { order.Status, order.RowVersion });

        var cancelResult = order.CancelOrder(request.RowVersion, clock.UtcNow);
        if (cancelResult.IsFailure)
        {
            return cancelResult.Error;
        }

        await orderRepository.SaveChangesAsync(cancellationToken);

        await clinicalGateway.NotifyDiagnosticOrderUpdatedAsync(order.ExamCaseId, cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "CANCEL_DIAGNOSTIC_ORDER",
                EntitySchema: "diagnostics",
                EntityName: "diagnostic_orders",
                EntityId: order.Id,
                Reason: request.CancelReason.Trim(),
                BeforeSnapshot: beforeSnapshot,
                AfterSnapshot: JsonSerializer.Serialize(new { order.Status, order.RowVersion })),
            cancellationToken);

        var updatedCase = await clinicalGateway.GetCaseSnapshotAsync(order.ExamCaseId, cancellationToken) ?? caseSnapshot;
        return DiagnosticOrderMapper.ToDetailDto(order, order.DiagnosticService, updatedCase);
    }
}
