using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.GetExamCaseById;

internal sealed class GetExamCaseByIdQueryHandler(
    IExamCaseRepository examCaseRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway)
    : IRequestHandler<GetExamCaseByIdQuery, Result<ExamCaseDetailDto>>
{
    public async Task<Result<ExamCaseDetailDto>> Handle(
        GetExamCaseByIdQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await examCaseRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.Id}'.");
        }

        var specialtyIds = examCase.Stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);

        return ExamCaseMapper.ToDetailDto(examCase, specialties, orders);
    }
}
