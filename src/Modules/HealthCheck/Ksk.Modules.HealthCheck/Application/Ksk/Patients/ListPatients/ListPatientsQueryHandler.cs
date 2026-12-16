using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.ListPatients;

internal sealed class ListPatientsQueryHandler(IPatientRepository patientRepository)
    : IRequestHandler<ListPatientsQuery, Result<IReadOnlyList<PatientDto>>>
{
    public async Task<Result<IReadOnlyList<PatientDto>>> Handle(
        ListPatientsQuery request,
        CancellationToken cancellationToken)
    {
        var patients = await patientRepository.SearchAsync(
            request.Search,
            request.CitizenId,
            request.FullName,
            request.PhoneNumber,
            cancellationToken);

        IReadOnlyList<PatientDto> dtos = patients.Select(PatientMapper.ToDto).ToList();
        return Result.Success(dtos);
    }
}
