using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.UpdatePatient;

public sealed record UpdatePatientCommand(
    Guid Id,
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
