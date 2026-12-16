using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.UpdatePatient;

internal sealed class UpdatePatientCommandHandler(
    IPatientRepository patientRepository,
    IClock clock)
    : IRequestHandler<UpdatePatientCommand, Result<PatientDto>>
{
    public async Task<Result<PatientDto>> Handle(
        UpdatePatientCommand request,
        CancellationToken cancellationToken)
    {
        var patient = await patientRepository.GetByIdAsync(request.Id, cancellationToken);
        if (patient is null)
        {
            return Error.NotFound(
                "Patient.NotFound",
                $"Không tìm thấy hồ sơ bệnh nhân '{request.Id}'.");
        }

        var idType = request.CitizenIdType.Trim().ToUpperInvariant();
        var nationality = request.NationalityCode.Trim().ToUpperInvariant();
        var citizenId = request.CitizenId.Trim();

        if (await patientRepository.ExistsByIdentityAsync(idType, nationality, citizenId, patient.Id, cancellationToken))
        {
            return Error.Conflict(
                "Patient.DuplicateIdentity",
                $"Đã tồn tại người khám khác mang giấy tờ '{idType}' số '{citizenId}' ({nationality}).");
        }

        patient.CitizenIdType = idType;
        patient.NationalityCode = nationality;
        patient.CitizenId = citizenId;
        patient.CitizenIdIssuedDate = request.CitizenIdIssuedDate;
        patient.CitizenIdIssuedPlace = TrimOrNull(request.CitizenIdIssuedPlace);
        patient.FullName = request.FullName.Trim();
        patient.DateOfBirth = request.DateOfBirth;
        patient.Gender = request.Gender.Trim().ToUpperInvariant();
        patient.Ethnicity = TrimOrNull(request.Ethnicity);
        patient.BloodType = string.IsNullOrWhiteSpace(request.BloodType) ? null : request.BloodType.Trim().ToUpperInvariant();
        patient.PhoneNumber = TrimOrNull(request.PhoneNumber);
        patient.CurrentProvince = request.CurrentProvince.Trim();
        patient.CurrentWard = request.CurrentWard.Trim();
        patient.CurrentStreetAddress = TrimOrNull(request.CurrentStreetAddress);
        patient.Occupation = TrimOrNull(request.Occupation);
        patient.WorkplaceName = TrimOrNull(request.WorkplaceName);
        patient.LatestPortraitUrl = TrimOrNull(request.LatestPortraitUrl);
        patient.UpdatedAt = clock.UtcNow;

        await patientRepository.SaveChangesAsync(cancellationToken);

        return PatientMapper.ToDto(patient);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
