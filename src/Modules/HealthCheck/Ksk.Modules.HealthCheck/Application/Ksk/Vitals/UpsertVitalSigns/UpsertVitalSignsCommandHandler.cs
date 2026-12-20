using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Vitals.UpsertVitalSigns;

internal sealed class UpsertVitalSignsCommandHandler(
    IVitalSignsRepository vitalSignsRepository,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IPractitionerAuthorizer practitionerAuthorizer,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<UpsertVitalSignsCommand, Result<VitalSignsDto>>
{
    public async Task<Result<VitalSignsDto>> Handle(
        UpsertVitalSignsCommand request,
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

        var examCase = await vitalSignsRepository.GetCaseWithVitalsAndStationsAsync(
            request.ExamCaseId,
            cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var statusResult = examCase.EnsureEditableForVitals();
        if (statusResult.IsFailure)
        {
            return statusResult.Error;
        }

        var now = clock.UtcNow;
        var isUpdate = examCase.VitalSign is not null;
        string? beforeSnapshot = null;
        VitalSign vitalSign;

        if (!isUpdate)
        {
            var createResult = VitalSign.Create(
                examCase.Id,
                request.HeightCm,
                request.WeightKg,
                request.PulseRate,
                request.SystolicBp,
                request.DiastolicBp,
                request.RespiratoryRate,
                request.TemperatureC,
                request.PhysicalClassification,
                request.ExtraMetricsJson,
                practitioner.PractitionerId,
                now);

            if (createResult.IsFailure)
            {
                return createResult.Error;
            }

            vitalSign = createResult.Value;
            examCase.VitalSign = vitalSign;
            vitalSignsRepository.AddVitalSign(vitalSign);
        }
        else
        {
            vitalSign = examCase.VitalSign!;
            if (!request.RowVersion.HasValue)
            {
                return Error.Validation(
                    "VitalSigns.RowVersionRequired",
                    "Bắt buộc truyền rowVersion hiện tại khi cập nhật sinh hiệu đã đo để chống ghi đè đồng thời.");
            }

            beforeSnapshot = SerializeSnapshot(vitalSign);

            var updateResult = vitalSign.Update(
                request.HeightCm,
                request.WeightKg,
                request.PulseRate,
                request.SystolicBp,
                request.DiastolicBp,
                request.RespiratoryRate,
                request.TemperatureC,
                request.PhysicalClassification,
                request.ExtraMetricsJson,
                practitioner.PractitionerId,
                request.RowVersion.Value,
                now);

            if (updateResult.IsFailure)
            {
                return updateResult.Error;
            }
        }

        if (examCase.Status == ExamCaseStatuses.Amended)
        {
            examCase.MarkAmendmentChanged();
        }
        else
        {
            var diagnosticOrders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);
            examCase.SyncClinicalReadiness(
                hasVitalSign: true,
                examCase.Stations,
                diagnosticOrders.Select(o => (o.IsRequired, o.Status)).ToList());
        }

        await vitalSignsRepository.SaveChangesAsync(cancellationToken);

        if (isUpdate || examCase.Status == ExamCaseStatuses.Amended)
        {
            var action = examCase.Status == ExamCaseStatuses.Amended
                ? "AMEND_VITAL_SIGNS"
                : "UPDATE_VITAL_SIGNS";

            await auditLogWriter.WriteAsync(
                new AuditLogEntry(
                    Action: action,
                    EntitySchema: "ksk",
                    EntityName: "vital_signs",
                    EntityId: vitalSign.Id,
                    Reason: string.IsNullOrWhiteSpace(request.Reason)
                        ? $"Cập nhật thể lực/sinh hiệu hồ sơ {examCase.CaseCode}"
                        : request.Reason.Trim(),
                    BeforeSnapshot: beforeSnapshot,
                    AfterSnapshot: SerializeSnapshot(vitalSign)),
                cancellationToken);
        }

        var lookupDto = new PractitionerLookupDto(
            practitioner.PractitionerId,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber);

        return VitalSignsMapper.ToDto(vitalSign, lookupDto);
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
                    "VitalSigns.PractitionerMismatch",
                    "Không thể ghi nhận sinh hiệu dưới tên nhân sự y tế khác với tài khoản đang đăng nhập.");
            }

            return ownResult;
        }

        return await practitionerAuthorizer.AuthorizeActiveLicenseAsync(actorUserId, cancellationToken);
    }

    private static string SerializeSnapshot(VitalSign vitalSign) =>
        JsonSerializer.Serialize(new
        {
            vitalSign.ExamCaseId,
            vitalSign.HeightCm,
            vitalSign.WeightKg,
            Bmi = VitalSign.CalculateBmi(vitalSign.HeightCm, vitalSign.WeightKg) ?? vitalSign.Bmi,
            vitalSign.PulseRate,
            vitalSign.SystolicBp,
            vitalSign.DiastolicBp,
            vitalSign.RespiratoryRate,
            vitalSign.TemperatureC,
            vitalSign.PhysicalClassification,
            vitalSign.RecordedBy,
            vitalSign.RowVersion
        }, KskJsonOptions.CamelCase);
}
