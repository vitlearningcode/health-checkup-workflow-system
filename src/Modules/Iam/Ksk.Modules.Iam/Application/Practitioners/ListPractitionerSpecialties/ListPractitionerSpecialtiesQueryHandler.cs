using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.ListPractitionerSpecialties;

internal sealed class ListPractitionerSpecialtiesQueryHandler(IPractitionerRepository practitionerRepository)
    : IRequestHandler<ListPractitionerSpecialtiesQuery, Result<IReadOnlyList<PractitionerSpecialtyAssignmentDto>>>
{
    public async Task<Result<IReadOnlyList<PractitionerSpecialtyAssignmentDto>>> Handle(
        ListPractitionerSpecialtiesQuery request,
        CancellationToken cancellationToken)
    {
        if (!await practitionerRepository.ExistsByIdAsync(request.PractitionerId, cancellationToken))
        {
            return Error.NotFound(
                "Iam.PractitionerNotFound",
                "Không tìm thấy hồ sơ nhân sự y tế.");
        }

        var assignments = await practitionerRepository.ListAssignmentsAsync(
            request.PractitionerId,
            cancellationToken);

        IReadOnlyList<PractitionerSpecialtyAssignmentDto> dtos = assignments
            .Select(PractitionerSpecialtyAssignmentDto.FromEntity)
            .ToList();

        return Result.Success(dtos);
    }
}
