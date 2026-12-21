using FluentValidation;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.BatchExamineInternalMedicine;

public sealed record InternalMedicineStationExamineItem(
    Guid StationId,
    string TargetStatus,
    string? SpecialtyConclusion,
    short? SpecialtyClassification,
    IReadOnlyList<ParameterObservationInput> Observations,
    int RowVersion);

public sealed record BatchExamineInternalMedicineCommand(
    Guid ExamCaseId,
    IReadOnlyList<InternalMedicineStationExamineItem> Items,
    string? Reason = null) : IRequest<Result<IReadOnlyList<ClinicalStationDetailDto>>>;

internal sealed class BatchExamineInternalMedicineCommandValidator : AbstractValidator<BatchExamineInternalMedicineCommand>
{
    public BatchExamineInternalMedicineCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Phải chọn ít nhất một mục chuyên khoa Nội để lưu/ký gom.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.StationId)
                .NotEmpty()
                .WithMessage("Mã trạm khám không được để trống.");

            item.RuleFor(i => i.TargetStatus)
                .NotEmpty()
                .Must(s =>
                {
                    var n = s.Trim().ToUpperInvariant();
                    return n is StationStatuses.InProgress or StationStatuses.Completed;
                })
                .WithMessage("targetStatus chỉ chấp nhận IN_PROGRESS hoặc COMPLETED.");

            item.RuleFor(i => i.SpecialtyClassification)
                .InclusiveBetween((short)1, (short)5)
                .When(i => i.SpecialtyClassification.HasValue)
                .WithMessage("Phân loại chuyên khoa phải từ Loại I (1) đến Loại V (5).");

            item.RuleFor(i => i.RowVersion)
                .GreaterThan(0)
                .WithMessage("rowVersion phải lớn hơn 0.");

            item.RuleFor(i => i.Observations)
                .NotNull()
                .WithMessage("Danh sách chỉ số lâm sàng không được null.");
        });
    }
}

internal sealed class BatchExamineInternalMedicineCommandHandler(
    IClinicalStationRepository stationRepository,
    IParameterValueValidator parameterValueValidator,
    IPractitionerAuthorizer practitionerAuthorizer,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<BatchExamineInternalMedicineCommand, Result<IReadOnlyList<ClinicalStationDetailDto>>>
{
    private const string InternalMedicineRootCode = "NOI";

    public async Task<Result<IReadOnlyList<ClinicalStationDetailDto>>> Handle(
        BatchExamineInternalMedicineCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        var duplicateStation = request.Items
            .GroupBy(i => i.StationId)
            .FirstOrDefault(g => g.Count() > 1);

        if (duplicateStation is not null)
        {
            return Error.Validation(
                "ClinicalStation.DuplicateStation",
                $"Trạm khám '{duplicateStation.Key}' bị gửi trùng lặp trong yêu cầu ký gom.");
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
                $"Chỉ cho phép ký gom các mục Nội khoa khi hồ sơ ở trạng thái IN_PROGRESS hoặc AMENDED (hiện tại: '{examCase.Status}').");
        }

        var stationMap = examCase.Stations.ToDictionary(s => s.Id);
        var targetStations = new List<(InternalMedicineStationExamineItem Item, Domain.Ksk.Entities.StationExecution Station)>(request.Items.Count);

        foreach (var item in request.Items)
        {
            if (!stationMap.TryGetValue(item.StationId, out var station))
            {
                return Error.NotFound(
                    "ClinicalStation.NotFound",
                    $"Không tìm thấy trạm khám '{item.StationId}' thuộc hồ sơ '{examCase.CaseCode}'.");
            }

            targetStations.Add((item, station));
        }

        var targetSpecialtyIds = targetStations.Select(t => t.Station.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(targetSpecialtyIds, cancellationToken);

        var parentIds = specialties.Values
            .Where(s => s.ParentSpecialtyId.HasValue)
            .Select(s => s.ParentSpecialtyId!.Value)
            .Distinct()
            .ToArray();

        var parentSpecialties = await specialtyLookup.GetByIdsAsync(parentIds, cancellationToken);

        // Ensure every station belongs to child specialties under root NOI group and caller is authorized
        AuthorizedPractitionerDto? authorizedPractitioner = null;
        foreach (var (_, station) in targetStations)
        {
            if (!specialties.TryGetValue(station.SpecialtyId, out var spec) ||
                !spec.ParentSpecialtyId.HasValue ||
                !parentSpecialties.TryGetValue(spec.ParentSpecialtyId.Value, out var parent) ||
                !string.Equals(parent.Code, InternalMedicineRootCode, StringComparison.OrdinalIgnoreCase))
            {
                return Error.Unprocessable(
                    "ClinicalStation.NotInternalMedicineChild",
                    $"Trạm khám '{spec?.Name ?? station.SpecialtyId.ToString()}' không thuộc nhóm 8 mục con của Nội khoa (NOI).");
            }

            var authResult = await practitionerAuthorizer.AuthorizeSpecialtyStationAsync(
                actorUserId.Value,
                station.SpecialtyId,
                cancellationToken);

            if (authResult.IsFailure)
            {
                return authResult.Error;
            }

            authorizedPractitioner = authResult.Value;
        }

        var practitioner = authorizedPractitioner!;
        var allParamDefs = await stationRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            targetSpecialtyIds,
            examCase.Patient.Gender,
            cancellationToken);

        var paramsBySpecialty = allParamDefs
            .GroupBy(p => p.SpecialtyId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Domain.Catalog.Entities.ClinicalParameterDef>)g.ToList());

        var now = clock.UtcNow;
        var beforeSnapshots = new List<(Guid StationId, string BeforeJson)>();
        Error? txError = null;

        await stationRepository.ExecuteInTransactionAsync(async ct =>
        {
            foreach (var (item, station) in targetStations)
            {
                var specParams = paramsBySpecialty.TryGetValue(station.SpecialtyId, out var list) ? list : [];
                var targetStatus = item.TargetStatus.Trim().ToUpperInvariant();

                var applyResult = ExamineStationCommandHandler.ValidateAndApplyStation(
                    examCase,
                    station,
                    specParams,
                    targetStatus,
                    item.SpecialtyConclusion,
                    item.SpecialtyClassification,
                    item.Observations,
                    practitioner.PractitionerId,
                    item.RowVersion,
                    now,
                    parameterValueValidator,
                    stationRepository);

                if (applyResult.IsFailure)
                {
                    txError = applyResult.Error;
                    return;
                }

                beforeSnapshots.Add((station.Id, applyResult.Value));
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

            if (examCase.Status == ExamCaseStatuses.Amended)
            {
                foreach (var (stationId, beforeJson) in beforeSnapshots)
                {
                    var station = stationMap[stationId];
                    await auditLogWriter.WriteAsync(
                        new AuditLogEntry(
                            Action: "AMEND_STATION_EXAM",
                            EntitySchema: "ksk",
                            EntityName: "station_executions",
                            EntityId: station.Id,
                            Reason: string.IsNullOrWhiteSpace(request.Reason)
                                ? $"Ký gom/cập nhật Nội khoa trong trạng thái AMENDED cho hồ sơ {examCase.CaseCode}"
                                : request.Reason.Trim(),
                            BeforeSnapshot: beforeJson,
                            AfterSnapshot: ExamineStationCommandHandler.SerializeStationSnapshot(station)),
                        ct);
                }
            }
        }, cancellationToken);

        if (txError is not null)
        {
            return txError;
        }

        var pracLookup = new PractitionerLookupDto(
            practitioner.PractitionerId,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber);

        var resultDtos = targetStations
            .Select(t =>
            {
                specialties.TryGetValue(t.Station.SpecialtyId, out var spec);
                var specParams = paramsBySpecialty.TryGetValue(t.Station.SpecialtyId, out var list) ? list : [];
                return ClinicalStationMapper.ToDetailDto(examCase, t.Station, spec, pracLookup, specParams);
            })
            .ToList();

        return Result.Success<IReadOnlyList<ClinicalStationDetailDto>>(resultDtos);
    }
}
