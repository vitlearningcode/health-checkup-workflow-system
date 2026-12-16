using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;

public sealed record CreatePatientCommand(
    string CitizenIdType,
    string NationalityCode,
    string CitizenId,
    DateOnly? CitizenIdIssuedDate,
    string? CitizenIdIssuedPlace,
    string FullName,
    DateOnly DateOfBirth,
    string Gender,
    string? Ethnicity,
    string? BloodType,
    string? PhoneNumber,
    string CurrentProvince,
    string CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation,
    string? WorkplaceName,
    string? LatestPortraitUrl) : IRequest<Result<PatientDto>>;
