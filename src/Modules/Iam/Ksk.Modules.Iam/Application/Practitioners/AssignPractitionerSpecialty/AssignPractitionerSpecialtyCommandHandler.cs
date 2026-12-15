using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.AssignPractitionerSpecialty;

internal sealed class AssignPractitionerSpecialtyCommandHandler(
    IPractitionerRepository practitionerRepository,
    ISpecialtyRepository specialtyRepository)
    : IRequestHandler<AssignPractitionerSpecialtyCommand, Result<PractitionerSpecialtyAssignmentDto>>
{
    public async Task<Result<PractitionerSpecialtyAssignmentDto>> Handle(
        AssignPractitionerSpecialtyCommand request,
        CancellationToken cancellationToken)
    {
        if (!await practitionerRepository.ExistsByIdAsync(request.PractitionerId, cancellationToken))
        {
            return Error.NotFound(
                "Iam.PractitionerNotFound",
                "Không tìm thấy hồ sơ nhân sự y tế.");
        }

        var specialty = await specialtyRepository.GetByIdAsync(request.SpecialtyId, cancellationToken);
        if (specialty is null)
        {
            return Error.NotFound(
                "Iam.SpecialtyNotFound",
                "Không tìm thấy chuyên khoa được chọn để phân công.");
        }

        if (!specialty.IsActive)
        {
            return Error.Unprocessable(
                "Iam.SpecialtyInactive",
                $"Chuyên khoa '{specialty.Name}' hiện đang ngừng hoạt động.");
        }

        if (await practitionerRepository.AssignmentPeriodExistsAsync(
                request.PractitionerId,
                request.SpecialtyId,
                request.EffectiveFrom,
                cancellationToken))
        {
            return Error.Conflict(
                "Iam.DuplicateSpecialtyAssignment",
                "Nhân sự đã được phân công chuyên khoa này tại ngày hiệu lực đã chọn.");
        }

        var assignment = new PractitionerSpecialty
        {
            Id = Guid.NewGuid(),
            PractitionerId = request.PractitionerId,
            SpecialtyId = request.SpecialtyId,
            AssignmentDecisionNo = request.AssignmentDecisionNo.Trim(),
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            IsActive = request.IsActive,
            Specialty = specialty
        };

        practitionerRepository.AddAssignment(assignment);
        await practitionerRepository.SaveChangesAsync(cancellationToken);

        return PractitionerSpecialtyAssignmentDto.FromEntity(assignment);
    }
}
