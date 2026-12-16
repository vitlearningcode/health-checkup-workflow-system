using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.UpdateSpecialty;

public sealed record UpdateSpecialtyCommand(
    Guid Id,
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    bool IsLeaf,
    decimal DefaultPrice,
    short DisplayOrder,
    bool IsActive) : IRequest<Result<SpecialtyDto>>;
