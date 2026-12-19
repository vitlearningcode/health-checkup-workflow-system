using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;

internal sealed class CreatePatientCommandHandler(
    IPatientRepository patientRepository,
    IClock clock)
    : IRequestHandler<CreatePatientCommand, Result<PatientDto>>
{
    public async Task<Result<PatientDto>> Handle(
        CreatePatientCommand request,
        CancellationToken cancellationToken)
    {
        var idType = request.CitizenIdType.Trim().ToUpperInvariant();
        var nationality = request.NationalityCode.Trim().ToUpperInvariant();
        var citizenId = request.CitizenId.Trim();

        if (await patientRepository.ExistsByIdentityAsync(idType, nationality, citizenId, null, cancellationToken))
        {
            return Error.Conflict(
                "Patient.DuplicateIdentity",
                $"Đã tồn tại người khám mang giấy tờ '{idType}' số '{citizenId}' ({nationality}).");
        }

        var now = clock.UtcNow;
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            CitizenIdType = idType,
            NationalityCode = nationality,
            CitizenId = citizenId,
            CitizenIdIssuedDate = request.CitizenIdIssuedDate,
            CitizenIdIssuedPlace = TrimOrNull(request.CitizenIdIssuedPlace),
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender.Trim().ToUpperInvariant(),
            Ethnicity = TrimOrNull(request.Ethnicity),
            BloodType = string.IsNullOrWhiteSpace(request.BloodType) ? null : request.BloodType.Trim().ToUpperInvariant(),
            PhoneNumber = TrimOrNull(request.PhoneNumber),
            CurrentProvince = request.CurrentProvince.Trim(),
            CurrentWard = request.CurrentWard.Trim(),
            CurrentStreetAddress = TrimOrNull(request.CurrentStreetAddress),
            Occupation = TrimOrNull(request.Occupation),
            WorkplaceName = TrimOrNull(request.WorkplaceName),
            LatestPortraitUrl = TrimOrNull(request.LatestPortraitUrl),
            CreatedAt = now,
            UpdatedAt = now
        };

        patientRepository.Add(patient);
        await patientRepository.SaveChangesAsync(cancellationToken);

        return PatientMapper.ToDto(patient);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
