using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.AssignPractitionerSpecialty;

public sealed record AssignPractitionerSpecialtyCommand(
    Guid PractitionerId,
    Guid SpecialtyId,
    string AssignmentDecisionNo,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive = true) : IRequest<Result<PractitionerSpecialtyAssignmentDto>>;
