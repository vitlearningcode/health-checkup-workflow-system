using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.ListPatients;

public sealed record ListPatientsQuery(
    string? Search,
    string? CitizenId,
    string? FullName,
    string? PhoneNumber) : IRequest<Result<IReadOnlyList<PatientDto>>>;
