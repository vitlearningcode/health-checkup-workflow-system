using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.ListSpecialties;

public sealed record ListSpecialtiesQuery(
    bool Tree = false,
    bool OnlyLeaf = false,
    bool ActiveOnly = false) : IRequest<Result<IReadOnlyList<SpecialtyDto>>>;
