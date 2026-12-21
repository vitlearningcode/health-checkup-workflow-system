using FluentValidation;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExemptStation;

public sealed record ExemptStationCommand(
    Guid ExamCaseId,
    Guid StationId,
    string ExemptionReason,
    int? RowVersion = null) : IRequest<Result<ClinicalStationDetailDto>>;

internal sealed class ExemptStationCommandValidator : AbstractValidator<ExemptStationCommand>
{
    public ExemptStationCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.StationId)
            .NotEmpty()
            .WithMessage("Mã trạm khám không được để trống.");

        RuleFor(x => x.ExemptionReason)
            .NotEmpty()
            .MinimumLength(5)
            .WithMessage("Lý do miễn khám phải có tối thiểu 5 ký tự.");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .When(x => x.RowVersion.HasValue)
            .WithMessage("rowVersion phải lớn hơn 0.");
    }
}

internal sealed class ExemptStationCommandHandler(
    IClinicalStationRepository stationRepository,
    IPractitionerAuthorizer practitionerAuthorizer,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<ExemptStationCommand, Result<ClinicalStationDetailDto>>
{
    public async Task<Result<ClinicalStationDetailDto>> Handle(
        ExemptStationCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        var examCase = await stationRepository.GetCaseWithStationsAndObservationsAsync(
            request.ExamCaseId,
            cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        if (examCase.Status is not (ExamCaseStatuses.InProgress or ExamCaseStatuses.Amended))
        {
            return Error.Unprocessable(
                "ClinicalStation.InvalidCaseStatus",
                $"Chỉ cho phép miễn khám khi hồ sơ ở trạng thái IN_PROGRESS hoặc AMENDED (hiện tại: '{examCase.Status}').");
        }

        var station = examCase.Stations.FirstOrDefault(s => s.Id == request.StationId);
        if (station is null)
        {
            return Error.NotFound(
                "ClinicalStation.NotFound",
                $"Không tìm thấy trạm khám '{request.StationId}' thuộc hồ sơ '{examCase.CaseCode}'.");
        }

        var authResult = await practitionerAuthorizer.AuthorizeSpecialtyStationAsync(
            actorUserId.Value,
            station.SpecialtyId,
            cancellationToken);

        if (authResult.IsFailure)
        {
            return authResult.Error;
        }

        var practitioner = authResult.Value;
        var beforeSnapshot = ExamineStationCommandHandler.SerializeStationSnapshot(station);
        Error? domainError = null;

        await stationRepository.ExecuteInTransactionAsync(async ct =>
        {
            // Trigger-safe order: validate exemption rules BEFORE deleting draft observations
            if (!station.AllowExemption)
            {
                domainError = Error.Unprocessable(
                    "ClinicalStation.ExemptionNotAllowed",
                    "Trạm chuyên khoa này không cho phép miễn khám theo cấu hình gói/biểu mẫu.");
                return;
            }

            if (request.RowVersion.HasValue && station.RowVersion != request.RowVersion.Value)
            {
                domainError = Error.Conflict(
                    "ClinicalStation.ConcurrencyConflict",
                    "Trạm khám đã được cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
                return;
            }

            var trimmedReason = request.ExemptionReason.Trim();
            if (trimmedReason.Length < 5)
            {
                domainError = Error.Validation(
                    "ClinicalStation.InvalidExemptionReason",
                    "Lý do miễn khám phải có tối thiểu 5 ký tự.");
                return;
            }

            // Trigger trg_station_integrity_guard requires clinical_observations to be deleted BEFORE status = 'EXEMPTED'
            if (station.Observations.Count > 0)
            {
                stationRepository.RemoveObservations(station.Observations.ToList());
                station.Observations.Clear();
                await stationRepository.SaveChangesAsync(ct);
            }

            var exemptResult = station.Exempt(
                trimmedReason,
                practitioner.PractitionerId,
                request.RowVersion,
                clock.UtcNow);

            if (exemptResult.IsFailure)
            {
                domainError = exemptResult.Error;
                return;
            }

            if (examCase.Status == ExamCaseStatuses.Amended)
            {
                examCase.MarkAmendmentChanged();
            }
            else
            {
                var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, ct);
                examCase.SyncClinicalReadiness(
                    examCase.VitalSign is not null,
                    examCase.Stations,
                    orders.Select(o => (o.IsRequired, o.Status)).ToList());
            }

            await stationRepository.SaveChangesAsync(ct);

            await auditLogWriter.WriteAsync(
                new AuditLogEntry(
                    Action: "EXEMPT_STATION",
                    EntitySchema: "ksk",
                    EntityName: "station_executions",
                    EntityId: station.Id,
                    Reason: trimmedReason,
                    BeforeSnapshot: beforeSnapshot,
                    AfterSnapshot: ExamineStationCommandHandler.SerializeStationSnapshot(station)),
                ct);
        }, cancellationToken);

        if (domainError is not null)
        {
            return domainError;
        }

        var specialty = await specialtyLookup.GetByIdAsync(station.SpecialtyId, cancellationToken);
        var pracLookup = new PractitionerLookupDto(
            practitioner.PractitionerId,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber);

        var paramDefs = await stationRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            [station.SpecialtyId],
            examCase.Patient.Gender,
            cancellationToken);

        return ClinicalStationMapper.ToDetailDto(examCase, station, specialty, pracLookup, paramDefs);
    }
}
