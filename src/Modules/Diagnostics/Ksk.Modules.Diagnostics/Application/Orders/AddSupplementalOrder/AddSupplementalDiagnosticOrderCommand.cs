using System.Text.Json;
using FluentValidation;
using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.Diagnostics.Domain;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Orders.AddSupplementalOrder;

public sealed record AddSupplementalDiagnosticOrderCommand(
    Guid ExamCaseId,
    Guid DiagnosticServiceId,
    Guid? OrderedFromStationId = null,
    bool? IsRequired = true,
    string? Reason = null) : IRequest<Result<DiagnosticOrderDetailDto>>;

internal sealed class AddSupplementalDiagnosticOrderCommandValidator : AbstractValidator<AddSupplementalDiagnosticOrderCommand>
{
    public AddSupplementalDiagnosticOrderCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.DiagnosticServiceId)
            .NotEmpty()
            .WithMessage("Mã dịch vụ cận lâm sàng không được để trống.");
    }
}

internal sealed class AddSupplementalDiagnosticOrderCommandHandler(
    IDiagnosticOrderRepository orderRepository,
    IDiagnosticServiceRepository serviceRepository,
    IExamCaseClinicalGateway clinicalGateway,
    IPractitionerAuthorizer practitionerAuthorizer,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<AddSupplementalDiagnosticOrderCommand, Result<DiagnosticOrderDetailDto>>
{
    public async Task<Result<DiagnosticOrderDetailDto>> Handle(
        AddSupplementalDiagnosticOrderCommand request,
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

        var caseValidation = await clinicalGateway.ValidateCaseForClinicalActionAsync(
            request.ExamCaseId,
            request.OrderedFromStationId,
            cancellationToken);

        if (caseValidation.IsFailure)
        {
            return caseValidation.Error;
        }

        var caseSnapshot = caseValidation.Value;
        var service = await serviceRepository.GetByIdAsync(request.DiagnosticServiceId, cancellationToken);
        if (service is null)
        {
            return Error.NotFound(
                "Diagnostics.ServiceNotFound",
                $"Không tìm thấy dịch vụ cận lâm sàng '{request.DiagnosticServiceId}'.");
        }

        if (!service.IsActive)
        {
            return Error.Unprocessable(
                "Diagnostics.ServiceInactive",
                $"Dịch vụ cận lâm sàng '{service.ServiceName}' đang ngừng sử dụng.");
        }

        if (await orderRepository.HasPendingOrderAsync(caseSnapshot.ExamCaseId, service.Id, cancellationToken))
        {
            return Error.Conflict(
                "Diagnostics.PendingOrderExists",
                $"Dịch vụ cận lâm sàng '{service.ServiceName}' đang ở trạng thái chờ kết quả cho hồ sơ '{caseSnapshot.CaseCode}'.");
        }

        var now = clock.UtcNow;
        var order = new DiagnosticOrder
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseSnapshot.ExamCaseId,
            OrderedFromStationId = request.OrderedFromStationId,
            DiagnosticServiceId = service.Id,
            ServiceNameSnapshot = service.ServiceName,
            PriceSnapshot = service.DefaultPrice,
            UnitSnapshot = service.Unit,
            RefRangeSnapshot = EfDiagnosticOrderGateway.BuildRefRangeSnapshot(service, caseSnapshot.Gender),
            OrderSource = DiagnosticOrderSources.DoctorSupplemental,
            IsRequired = request.IsRequired ?? true,
            Status = DiagnosticOrderStatuses.Ordered,
            AbnormalFlag = DiagnosticAbnormalFlags.Normal,
            OrderedBy = actorUserId.Value,
            OrderedAt = now,
            UpdatedAt = now,
            RowVersion = 1
        };

        orderRepository.Add(order);
        await orderRepository.SaveChangesAsync(cancellationToken);

        await clinicalGateway.NotifySupplementalDiagnosticOrderedAsync(
            caseSnapshot.ExamCaseId,
            order.IsRequired,
            cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "ADD_SUPPLEMENTAL_SERVICE",
                EntitySchema: "diagnostics",
                EntityName: "diagnostic_orders",
                EntityId: order.Id,
                Reason: string.IsNullOrWhiteSpace(request.Reason)
                    ? $"Chỉ định bổ sung CLS {service.ServiceName} cho hồ sơ {caseSnapshot.CaseCode}"
                    : request.Reason.Trim(),
                BeforeSnapshot: JsonSerializer.Serialize(new { CaseStatus = caseSnapshot.Status }),
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    order.ExamCaseId,
                    order.OrderedFromStationId,
                    order.DiagnosticServiceId,
                    service.ServiceCode,
                    order.OrderSource,
                    order.PriceSnapshot,
                    order.RefRangeSnapshot,
                    order.IsRequired,
                    order.Status
                })),
            cancellationToken);

        var updatedCase = await clinicalGateway.GetCaseSnapshotAsync(caseSnapshot.ExamCaseId, cancellationToken) ?? caseSnapshot;
        return DiagnosticOrderMapper.ToDetailDto(order, service, updatedCase);
    }
}
