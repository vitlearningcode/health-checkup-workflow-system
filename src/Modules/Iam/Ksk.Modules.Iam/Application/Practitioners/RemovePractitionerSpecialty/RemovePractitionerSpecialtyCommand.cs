using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.RemovePractitionerSpecialty;

public sealed record RemovePractitionerSpecialtyCommand(
    Guid PractitionerId,
    Guid AssignmentId) : IRequest<Result>;
