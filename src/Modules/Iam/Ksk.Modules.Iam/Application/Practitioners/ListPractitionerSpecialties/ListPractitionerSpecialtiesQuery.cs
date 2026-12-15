using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.ListPractitionerSpecialties;

public sealed record ListPractitionerSpecialtiesQuery(Guid PractitionerId)
    : IRequest<Result<IReadOnlyList<PractitionerSpecialtyAssignmentDto>>>;
