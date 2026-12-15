using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.UpdateSpecialtyPrice;

public sealed record UpdateSpecialtyPriceCommand(
    Guid Id,
    decimal DefaultPrice) : IRequest<Result<SpecialtyDto>>;
