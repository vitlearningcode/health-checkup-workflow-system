using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;
using System.Text.Json;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.AddSupplementalStation;

public sealed record AddSupplementalStationCommand(
    Guid ExamCaseId,
    Guid SpecialtyId,
    bool? IsRequired = true,
    string? Reason = null) : IRequest<Result<StationExecutionDto>>;

internal sealed class AddSupplementalStationCommandValidator : AbstractValidator<AddSupplementalStationCommand>
{
    public AddSupplementalStationCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.SpecialtyId)
            .NotEmpty()
            .WithMessage("Mã chuyên khoa bổ sung không được để trống.");
    }
}

internal sealed class AddSupplementalStationCommandHandler(
    IClinicalStationRepository stationRepository,
    ISpecialtyLookup specialtyLookup,
    IPractitionerAuthorizer practitionerAuthorizer,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<AddSupplementalStationCommand, Result<StationExecutionDto>>
{
    public async Task<Result<StationExecutionDto>> Handle(
        AddSupplementalStationCommand request,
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

        var specialty = await specialtyLookup.GetByIdAsync(request.SpecialtyId, cancellationToken);
        if (specialty is null)
        {
            return Error.NotFound(
                "Catalog.SpecialtyNotFound",
                $"Không tìm thấy chuyên khoa '{request.SpecialtyId}'.");
        }

        if (!specialty.IsActive || !specialty.IsLeaf)
        {
            return Error.Unprocessable(
                "Catalog.SpecialtyInvalid",
                $"Chuyên khoa '{specialty.Name}' phải là chuyên khoa lá đang hoạt động.");
        }

        if (specialty.Code == "SAN_PK" && examCase.Patient.Gender == PatientGenders.Male)
        {
            return Error.Unprocessable(
                "ExamCase.GenderRestrictedSpecialty",
                "Không thể chỉ định bổ sung chuyên khoa Sản phụ khoa cho bệnh nhân Nam.");
        }

        if (examCase.Stations.Any(s => s.SpecialtyId == specialty.Id))
        {
            return Error.Conflict(
                "ClinicalStation.AlreadyExists",
                $"Chuyên khoa '{specialty.Name}' đã tồn tại trong hồ sơ '{examCase.CaseCode}'.");
        }

        var now = clock.UtcNow;
        var station = new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = specialty.Id,
            OrderSource = StationOrderSources.DoctorSupplemental,
            PriceSnapshot = specialty.DefaultPrice,
            IsRequired = request.IsRequired ?? true,
            AllowExemption = false,
            Status = StationStatuses.Pending,
            OrderedBy = actorUserId.Value,
            OrderedAt = now,
            UpdatedAt = now,
            RowVersion = 1
        };

        var previousCaseStatus = examCase.Status;
        if (examCase.Status == ExamCaseStatuses.ReadyForConclusion && station.IsRequired)
        {
            examCase.RollbackReadyToInProgress();
        }
        else if (examCase.Status == ExamCaseStatuses.Amended)
        {
            examCase.MarkAmendmentChanged();
        }

        examCase.Stations.Add(station);
        stationRepository.AddStation(station);
        await stationRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "ADD_SUPPLEMENTAL_SERVICE",
                EntitySchema: "ksk",
                EntityName: "station_executions",
                EntityId: station.Id,
                Reason: string.IsNullOrWhiteSpace(request.Reason)
                    ? $"Chỉ định bổ sung chuyên khoa {specialty.Name} cho hồ sơ {examCase.CaseCode}"
                    : request.Reason.Trim(),
                BeforeSnapshot: JsonSerializer.Serialize(new { CaseStatus = previousCaseStatus }, KskJsonOptions.CamelCase),
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    station.ExamCaseId,
                    station.SpecialtyId,
                    SpecialtyCode = specialty.Code,
                    station.OrderSource,
                    station.PriceSnapshot,
                    station.IsRequired,
                    station.Status,
                    NewCaseStatus = examCase.Status
                }, KskJsonOptions.CamelCase)),
            cancellationToken);

        return new StationExecutionDto(
            station.Id,
            station.ExamCaseId,
            station.SpecialtyId,
            specialty.Code,
            specialty.Name,
            station.OrderSource,
            station.PriceSnapshot,
            station.IsRequired,
            station.AllowExemption,
            station.Status,
            station.ExemptionReason,
            station.SpecialtyConclusion,
            station.SpecialtyClassification,
            station.HasAbnormalFinding,
            station.OrderedBy,
            station.OrderedAt,
            station.PractitionerId,
            station.StartedAt,
            station.CompletedAt,
            station.RowVersion);
    }
}
