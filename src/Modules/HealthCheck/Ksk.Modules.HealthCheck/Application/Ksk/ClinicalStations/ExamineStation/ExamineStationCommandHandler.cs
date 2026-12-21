using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;

internal sealed class ExamineStationCommandHandler(
    IClinicalStationRepository stationRepository,
    IParameterValueValidator parameterValueValidator,
    IPractitionerAuthorizer practitionerAuthorizer,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<ExamineStationCommand, Result<ClinicalStationDetailDto>>
{
    public async Task<Result<ClinicalStationDetailDto>> Handle(
        ExamineStationCommand request,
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
                $"Chỉ cho phép ghi nhận khám chuyên khoa khi hồ sơ ở trạng thái IN_PROGRESS hoặc AMENDED (hiện tại: '{examCase.Status}').");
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
        var targetStatus = request.TargetStatus.Trim().ToUpperInvariant();

        var paramDefs = await stationRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            [station.SpecialtyId],
            examCase.Patient.Gender,
            cancellationToken);

        var validationResult = ValidateAndApplyStation(
            examCase,
            station,
            paramDefs,
            targetStatus,
            request.SpecialtyConclusion,
            request.SpecialtyClassification,
            request.Observations,
            practitioner.PractitionerId,
            request.RowVersion,
            clock.UtcNow,
            parameterValueValidator,
            stationRepository);

        if (validationResult.IsFailure)
        {
            return validationResult.Error;
        }

        if (examCase.Status == ExamCaseStatuses.Amended)
        {
            examCase.MarkAmendmentChanged();
        }
        else
        {
            var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);
            examCase.SyncClinicalReadiness(
                examCase.VitalSign is not null,
                examCase.Stations,
                orders.Select(o => (o.IsRequired, o.Status)).ToList());
        }

        await stationRepository.SaveChangesAsync(cancellationToken);

        if (examCase.Status == ExamCaseStatuses.Amended)
        {
            await auditLogWriter.WriteAsync(
                new AuditLogEntry(
                    Action: "AMEND_STATION_EXAM",
                    EntitySchema: "ksk",
                    EntityName: "station_executions",
                    EntityId: station.Id,
                    Reason: string.IsNullOrWhiteSpace(request.Reason)
                        ? $"Cập nhật kết quả trạm khám trong trạng thái AMENDED cho hồ sơ {examCase.CaseCode}"
                        : request.Reason.Trim(),
                    BeforeSnapshot: validationResult.Value,
                    AfterSnapshot: SerializeStationSnapshot(station)),
                cancellationToken);
        }

        var specialty = await specialtyLookup.GetByIdAsync(station.SpecialtyId, cancellationToken);
        var pracLookup = new PractitionerLookupDto(
            practitioner.PractitionerId,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber);

        return ClinicalStationMapper.ToDetailDto(examCase, station, specialty, pracLookup, paramDefs);
    }

    internal static Result<string> ValidateAndApplyStation(
        ExamCase examCase,
        StationExecution station,
        IReadOnlyList<ClinicalParameterDef> applicableParamDefs,
        string targetStatus,
        string? specialtyConclusion,
        short? specialtyClassification,
        IReadOnlyList<ParameterObservationInput> rawInputs,
        Guid practitionerId,
        int expectedRowVersion,
        DateTimeOffset utcNow,
        IParameterValueValidator validator,
        IClinicalStationRepository repository)
    {
        var duplicateParam = rawInputs
            .GroupBy(i => i.ParameterDefId)
            .FirstOrDefault(g => g.Count() > 1);

        if (duplicateParam is not null)
        {
            return Error.Validation(
                "ClinicalObservation.DuplicateParameter",
                $"Tham số '{duplicateParam.Key}' bị gửi trùng lặp trong cùng một trạm khám.");
        }

        var paramMap = applicableParamDefs.ToDictionary(p => p.Id);
        var validatedResults = new List<ValidatedObservationResult>();
        var clearedParamIds = new HashSet<Guid>();

        foreach (var input in rawInputs)
        {
            if (!paramMap.TryGetValue(input.ParameterDefId, out var paramDef))
            {
                return Error.Unprocessable(
                    "ClinicalObservation.ParameterNotApplicable",
                    $"Tham số '{input.ParameterDefId}' không thuộc chuyên khoa, biểu mẫu hoặc giới tính của bệnh nhân.");
            }

            if (input.IsEmpty)
            {
                if (targetStatus == StationStatuses.InProgress)
                {
                    clearedParamIds.Add(input.ParameterDefId);
                    continue;
                }

                if (paramDef.IsRequired)
                {
                    return Error.Unprocessable(
                        "ClinicalObservation.RequiredParameterMissing",
                        $"Tham số bắt buộc '{paramDef.ParamName}' chưa có giá trị.");
                }

                clearedParamIds.Add(input.ParameterDefId);
                continue;
            }

            var valResult = validator.Validate(
                paramDef,
                examCase.TemplateVersionId,
                station.SpecialtyId,
                examCase.Patient.Gender,
                input);

            if (valResult.IsFailure)
            {
                return valResult.Error;
            }

            validatedResults.Add(valResult.Value);
        }

        if (targetStatus == StationStatuses.Completed)
        {
            var existingNonClearedIds = station.Observations
                .Where(o => !clearedParamIds.Contains(o.ParameterDefId))
                .Select(o => o.ParameterDefId)
                .ToHashSet();

            var providedIds = validatedResults
                .Select(v => v.ParameterDefId)
                .Concat(existingNonClearedIds)
                .ToHashSet();

            var missingRequired = applicableParamDefs
                .FirstOrDefault(p => p.IsRequired && !providedIds.Contains(p.Id));

            if (missingRequired is not null)
            {
                return Error.Unprocessable(
                    "ClinicalObservation.RequiredParameterMissing",
                    $"Cần nhập đầy đủ tham số bắt buộc '{missingRequired.ParamName}' trước khi hoàn tất trạm khám.");
            }

            if (string.IsNullOrWhiteSpace(specialtyConclusion))
            {
                return Error.Unprocessable(
                    "ClinicalStation.ConclusionRequired",
                    "Bắt buộc nhập kết luận chuyên khoa (clinicalConclusion) khi hoàn tất trạm khám.");
            }

            if (examCase.PurposeType != ExamPurposeTypes.OnDemand && !specialtyClassification.HasValue)
            {
                return Error.Unprocessable(
                    "ClinicalStation.ClassificationRequired",
                    "Bắt buộc chọn phân loại sức khỏe chuyên khoa (Loại I - V) khi hoàn tất trạm khám.");
            }
        }

        var beforeSnapshot = SerializeStationSnapshot(station);

        // Compute abnormal flag across resulting observations (remaining + updated/inserted)
        var effectiveAbnormalFlags = station.Observations
            .Where(o => !clearedParamIds.Contains(o.ParameterDefId))
            .ToDictionary(o => o.ParameterDefId, o => o.AbnormalFlag);

        foreach (var v in validatedResults)
        {
            effectiveAbnormalFlags[v.ParameterDefId] = v.AbnormalFlag;
        }

        var hasAbnormalFinding = effectiveAbnormalFlags.Values
            .Any(flag => flag != ClinicalAbnormalFlags.Normal);

        var applyResult = station.ApplyExamination(
            targetStatus,
            specialtyConclusion,
            specialtyClassification,
            hasAbnormalFinding,
            practitionerId,
            expectedRowVersion,
            examCase.Status == ExamCaseStatuses.Amended,
            utcNow);

        if (applyResult.IsFailure)
        {
            return applyResult.Error;
        }

        if (clearedParamIds.Count > 0)
        {
            var toRemove = station.Observations
                .Where(o => clearedParamIds.Contains(o.ParameterDefId))
                .ToList();

            if (toRemove.Count > 0)
            {
                repository.RemoveObservations(toRemove);
                foreach (var item in toRemove)
                {
                    station.Observations.Remove(item);
                }
            }
        }

        var existingObsMap = station.Observations.ToDictionary(o => o.ParameterDefId);
        foreach (var v in validatedResults)
        {
            if (existingObsMap.TryGetValue(v.ParameterDefId, out var existing))
            {
                existing.ValueNumeric = v.ValueNumeric;
                existing.ValueText = v.ValueText;
                existing.ValueBool = v.ValueBool;
                existing.ValueCode = v.ValueCode;
                existing.AbnormalFlag = v.AbnormalFlag;
                existing.Note = v.Note;
                existing.UpdatedAt = utcNow;
            }
            else
            {
                var created = new ClinicalObservation
                {
                    Id = Guid.NewGuid(),
                    StationExecutionId = station.Id,
                    ParameterDefId = v.ParameterDefId,
                    ValueNumeric = v.ValueNumeric,
                    ValueText = v.ValueText,
                    ValueBool = v.ValueBool,
                    ValueCode = v.ValueCode,
                    AbnormalFlag = v.AbnormalFlag,
                    Note = v.Note,
                    UpdatedAt = utcNow
                };
                station.Observations.Add(created);
                repository.AddObservation(created);
            }
        }

        return Result.Success(beforeSnapshot);
    }

    internal static string SerializeStationSnapshot(StationExecution station) =>
        JsonSerializer.Serialize(new
        {
            station.ExamCaseId,
            station.SpecialtyId,
            station.Status,
            station.SpecialtyConclusion,
            station.SpecialtyClassification,
            station.HasAbnormalFinding,
            station.ExemptionReason,
            station.PractitionerId,
            station.RowVersion,
            ObservationCount = station.Observations.Count
        }, KskJsonOptions.CamelCase);
}
