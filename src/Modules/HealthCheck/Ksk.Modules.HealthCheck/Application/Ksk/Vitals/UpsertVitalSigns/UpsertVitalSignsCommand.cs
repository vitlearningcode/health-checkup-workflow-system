using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Vitals.UpsertVitalSigns;

public sealed record UpsertVitalSignsCommand(
    Guid ExamCaseId,
    decimal? HeightCm,
    decimal? WeightKg,
    short? PulseRate,
    short? SystolicBp,
    short? DiastolicBp,
    short? RespiratoryRate,
    decimal? TemperatureC,
    short? PhysicalClassification,
    string? ExtraMetricsJson = null,
    Guid? PractitionerId = null,
    int? RowVersion = null,
    string? Reason = null) : IRequest<Result<VitalSignsDto>>;
