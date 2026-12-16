using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.GetPatientById;

public sealed record GetPatientByIdQuery(Guid Id) : IRequest<Result<PatientDto>>;
