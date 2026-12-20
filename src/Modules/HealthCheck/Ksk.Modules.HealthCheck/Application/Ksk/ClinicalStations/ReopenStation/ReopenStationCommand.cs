using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ReopenStation;

public sealed record ReopenStationCommand(
    Guid ExamCaseId,
    Guid StationId,
    string Reason,
    int? RowVersion = null) : IRequest<Result<ClinicalStationDetailDto>>;

internal sealed class ReopenStationCommandValidator : AbstractValidator<ReopenStationCommand>
{
    public ReopenStationCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.StationId)
            .NotEmpty()
            .WithMessage("Mã trạm khám không được để trống.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .MinimumLength(5)
            .WithMessage("Lý do mở lại trạm khám phải có tối thiểu 5 ký tự.");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .When(x => x.RowVersion.HasValue)
            .WithMessage("rowVersion phải lớn hơn 0.");
    }
}

internal sealed class ReopenStationCommandHandler(
    IClinicalStationRepository stationRepository,
    IPractitionerAuthorizer practitionerAuthorizer,
    ISpecialtyLookup specialtyLookup,
    IPractitionerLookup practitionerLookup,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<ReopenStationCommand, Result<ClinicalStationDetailDto>>
{
    public async Task<Result<ClinicalStationDetailDto>> Handle(
        ReopenStationCommand request,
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

        var editableResult = examCase.EnsureEditableForClinicalExam();
        if (editableResult.IsFailure)
        {
            return editableResult.Error;
        }

        var station = examCase.Stations.FirstOrDefault(s => s.Id == request.StationId);
        if (station is null)
        {
            return Error.NotFound(
                "ClinicalStation.NotFound",
                $"Không tìm thấy trạm khám '{request.StationId}' thuộc hồ sơ '{examCase.CaseCode}'.");
        }

        // Layer 2 GPHN + specialty scope check; ADMIN may reopen operationally when not linked to a practitioner
        if (!currentUser.IsInRole(KskRoles.Admin))
        {
            var authResult = await practitionerAuthorizer.AuthorizeSpecialtyStationAsync(
                actorUserId.Value,
                station.SpecialtyId,
                cancellationToken);

            if (authResult.IsFailure)
            {
                return authResult.Error;
            }
        }

        var beforeSnapshot = ExamineStationCommandHandler.SerializeStationSnapshot(station);

        var reopenResult = station.Reopen(request.RowVersion, clock.UtcNow);
        if (reopenResult.IsFailure)
        {
            return reopenResult.Error;
        }

        if (examCase.Status == ExamCaseStatuses.ReadyForConclusion)
        {
            examCase.RollbackReadyToInProgress();
        }
        else if (examCase.Status == ExamCaseStatuses.Amended)
        {
            examCase.MarkAmendmentChanged();
        }

        await stationRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "REOPEN_STATION",
                EntitySchema: "ksk",
                EntityName: "station_executions",
                EntityId: station.Id,
                Reason: request.Reason.Trim(),
                BeforeSnapshot: beforeSnapshot,
                AfterSnapshot: ExamineStationCommandHandler.SerializeStationSnapshot(station)),
            cancellationToken);

        var specialty = await specialtyLookup.GetByIdAsync(station.SpecialtyId, cancellationToken);
        var pracLookup = station.PractitionerId.HasValue
            ? await practitionerLookup.GetByIdAsync(station.PractitionerId.Value, cancellationToken)
            : null;

        var paramDefs = await stationRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            [station.SpecialtyId],
            examCase.Patient.Gender,
            cancellationToken);

        return ClinicalStationMapper.ToDetailDto(examCase, station, specialty, pracLookup, paramDefs);
    }
}
