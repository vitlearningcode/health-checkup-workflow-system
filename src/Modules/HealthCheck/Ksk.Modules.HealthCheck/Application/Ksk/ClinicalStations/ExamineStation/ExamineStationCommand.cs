using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;

public sealed record ExamineStationCommand(
    Guid ExamCaseId,
    Guid StationId,
    string TargetStatus,
    string? SpecialtyConclusion,
    short? SpecialtyClassification,
    IReadOnlyList<ParameterObservationInput> Observations,
    int RowVersion,
    string? Reason = null) : IRequest<Result<ClinicalStationDetailDto>>;
