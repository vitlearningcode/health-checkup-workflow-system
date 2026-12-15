using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.RemovePractitionerSpecialty;

internal sealed class RemovePractitionerSpecialtyCommandHandler(IPractitionerRepository practitionerRepository)
    : IRequestHandler<RemovePractitionerSpecialtyCommand, Result>
{
    public async Task<Result> Handle(
        RemovePractitionerSpecialtyCommand request,
        CancellationToken cancellationToken)
    {
        var assignment = await practitionerRepository.GetAssignmentAsync(
            request.PractitionerId,
            request.AssignmentId,
            cancellationToken);

        if (assignment is null)
        {
            return Error.NotFound(
                "Iam.SpecialtyAssignmentNotFound",
                "Không tìm thấy bản ghi phân công chuyên khoa.");
        }

        practitionerRepository.RemoveAssignment(assignment);
        await practitionerRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
