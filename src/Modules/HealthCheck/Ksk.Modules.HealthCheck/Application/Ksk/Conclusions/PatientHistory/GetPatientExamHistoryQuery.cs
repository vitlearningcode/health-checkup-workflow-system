using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.PatientHistory;

public interface IPatientHistoryReadQueries
{
    Task<IReadOnlyList<PatientExamHistoryItemDto>> GetPatientExamHistoryAsync(
        Guid patientId,
        CancellationToken cancellationToken = default);
}

public sealed record GetPatientExamHistoryQuery(Guid PatientId)
    : IRequest<Result<IReadOnlyList<PatientExamHistoryItemDto>>>;

internal sealed class GetPatientExamHistoryQueryHandler(
    IPatientHistoryReadQueries readQueries,
    IConclusionRepository conclusionRepository)
    : IRequestHandler<GetPatientExamHistoryQuery, Result<IReadOnlyList<PatientExamHistoryItemDto>>>
{
    public async Task<Result<IReadOnlyList<PatientExamHistoryItemDto>>> Handle(
        GetPatientExamHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var exists = await conclusionRepository.PatientExistsAsync(request.PatientId, cancellationToken);
        if (!exists)
        {
            return Error.NotFound(
                "Patient.NotFound",
                $"Không tìm thấy bệnh nhân '{request.PatientId}'.");
        }

        var history = await readQueries.GetPatientExamHistoryAsync(request.PatientId, cancellationToken);
        return Result.Success(history);
    }
}
