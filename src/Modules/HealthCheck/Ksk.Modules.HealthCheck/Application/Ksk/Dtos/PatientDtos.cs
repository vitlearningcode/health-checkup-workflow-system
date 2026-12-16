using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Dtos;

public sealed record PatientDto(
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
    string? CurrentProvince,
    string? CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation,
    string? WorkplaceName,
    string? LatestPortraitUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal static class PatientMapper
{
    public static PatientDto ToDto(Patient patient) =>
        new(
            patient.Id,
            patient.CitizenIdType,
            patient.NationalityCode,
            patient.CitizenId,
            patient.CitizenIdIssuedDate,
            patient.CitizenIdIssuedPlace,
            patient.FullName,
            patient.DateOfBirth,
            patient.Gender,
            patient.Ethnicity,
            patient.BloodType,
            patient.PhoneNumber,
            patient.CurrentProvince,
            patient.CurrentWard,
            patient.CurrentStreetAddress,
            patient.Occupation,
            patient.WorkplaceName,
            patient.LatestPortraitUrl,
            patient.CreatedAt,
            patient.UpdatedAt);
}
