using System.Text.Json;
using FluentValidation;
using Ksk.Modules.Diagnostics.Application.Orders.Dtos;
using Ksk.Modules.Diagnostics.Domain;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Orders.EnterResult;

public sealed record EnterDiagnosticOrderResultCommand(
    Guid OrderId,
    decimal? ResultNumeric,
    string? ResultText,
    string? ResultDetailsJson,
    string? AbnormalFlag,
    string? AttachmentUrl,
    int RowVersion,
    Guid? PractitionerId = null,
    string? Reason = null) : IRequest<Result<DiagnosticOrderDetailDto>>;

internal sealed class EnterDiagnosticOrderResultCommandValidator : AbstractValidator<EnterDiagnosticOrderResultCommand>
{
    public EnterDiagnosticOrderResultCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("Mã phiếu cận lâm sàng không được để trống.");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .WithMessage("rowVersion phải lớn hơn 0.");

        RuleFor(x => x.AbnormalFlag)
            .Must(f => string.IsNullOrWhiteSpace(f) || DiagnosticAbnormalFlags.All.Contains(f.Trim().ToUpperInvariant()))
            .WithMessage("Cờ bất thường (abnormalFlag) không hợp lệ.");
    }
}

internal sealed class EnterDiagnosticOrderResultCommandHandler(
    IDiagnosticOrderRepository orderRepository,
    IExamCaseClinicalGateway clinicalGateway,
    IPractitionerAuthorizer practitionerAuthorizer,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<EnterDiagnosticOrderResultCommand, Result<DiagnosticOrderDetailDto>>
{
    public async Task<Result<DiagnosticOrderDetailDto>> Handle(
        EnterDiagnosticOrderResultCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        var practitionerResult = await ResolvePractitionerAsync(actorUserId.Value, request.PractitionerId, cancellationToken);
        if (practitionerResult.IsFailure)
        {
            return practitionerResult.Error;
        }

        var practitioner = practitionerResult.Value;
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
        var wasResulted = order.Status == DiagnosticOrderStatuses.Resulted;
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            order.Status,
            order.ResultNumeric,
            order.ResultText,
            order.ResultDetailsJson,
            order.AbnormalFlag,
            order.ResultedBy,
            order.RowVersion
        });

        var fallbackRefRange = EfDiagnosticOrderGateway.BuildRefRangeSnapshot(order.DiagnosticService, caseSnapshot.Gender);
        var enterResult = order.EnterResult(
            order.DiagnosticService,
            caseSnapshot.Gender,
            request.ResultNumeric,
            request.ResultText,
            request.ResultDetailsJson,
            request.AbnormalFlag,
            request.AttachmentUrl,
            practitioner.PractitionerId,
            request.RowVersion,
            fallbackRefRange,
            clock.UtcNow);

        if (enterResult.IsFailure)
        {
            return enterResult.Error;
        }

        await orderRepository.SaveChangesAsync(cancellationToken);

        await clinicalGateway.NotifyDiagnosticOrderUpdatedAsync(
            order.ExamCaseId,
            cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: wasResulted ? "UPDATE_DIAGNOSTIC_RESULT" : "ENTER_DIAGNOSTIC_RESULT",
                EntitySchema: "diagnostics",
                EntityName: "diagnostic_orders",
                EntityId: order.Id,
                Reason: string.IsNullOrWhiteSpace(request.Reason)
                    ? $"Trả kết quả CLS {order.ServiceNameSnapshot} cho hồ sơ {caseSnapshot.CaseCode}"
                    : request.Reason.Trim(),
                BeforeSnapshot: beforeSnapshot,
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    order.Status,
                    order.ResultNumeric,
                    order.ResultText,
                    order.ResultDetailsJson,
                    order.AbnormalFlag,
                    order.ResultedBy,
                    order.RowVersion
                })),
            cancellationToken);

        var updatedCase = await clinicalGateway.GetCaseSnapshotAsync(order.ExamCaseId, cancellationToken) ?? caseSnapshot;
        var pracLookup = new PractitionerLookupDto(
            practitioner.PractitionerId,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber);

        return DiagnosticOrderMapper.ToDetailDto(order, order.DiagnosticService, updatedCase, pracLookup);
    }

    private async Task<Result<AuthorizedPractitionerDto>> ResolvePractitionerAsync(
        Guid actorUserId,
        Guid? requestedPractitionerId,
        CancellationToken cancellationToken)
    {
        if (requestedPractitionerId.HasValue)
        {
            if (currentUser.IsInRole(KskRoles.Admin))
            {
                return await practitionerAuthorizer.AuthorizePractitionerByIdAsync(
                    requestedPractitionerId.Value,
                    cancellationToken);
            }

            var ownResult = await practitionerAuthorizer.AuthorizeActiveLicenseAsync(actorUserId, cancellationToken);
            if (ownResult.IsFailure)
            {
                return ownResult;
            }

            if (ownResult.Value.PractitionerId != requestedPractitionerId.Value)
            {
                return Error.Forbidden(
                    "Diagnostics.PractitionerMismatch",
                    "Không thể trả kết quả CLS dưới tên nhân sự y tế khác với tài khoản đang đăng nhập.");
            }

            return ownResult;
        }

        return await practitionerAuthorizer.AuthorizeActiveLicenseAsync(actorUserId, cancellationToken);
    }
}
