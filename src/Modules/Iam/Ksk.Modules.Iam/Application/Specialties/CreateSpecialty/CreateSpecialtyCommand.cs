using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.CreateSpecialty;

public sealed record CreateSpecialtyCommand(
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    bool IsLeaf,
    decimal DefaultPrice,
    short DisplayOrder,
    bool IsActive = true) : IRequest<Result<SpecialtyDto>>;
