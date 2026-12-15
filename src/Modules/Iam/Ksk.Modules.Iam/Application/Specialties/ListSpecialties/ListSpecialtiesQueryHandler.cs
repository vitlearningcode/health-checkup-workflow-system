using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.ListSpecialties;

internal sealed class ListSpecialtiesQueryHandler(ISpecialtyRepository specialtyRepository)
    : IRequestHandler<ListSpecialtiesQuery, Result<IReadOnlyList<SpecialtyDto>>>
{
    public async Task<Result<IReadOnlyList<SpecialtyDto>>> Handle(
        ListSpecialtiesQuery request,
        CancellationToken cancellationToken)
    {
        var specialties = await specialtyRepository.ListAsync(request.ActiveOnly, cancellationToken);

        if (request.OnlyLeaf)
        {
            IReadOnlyList<SpecialtyDto> leafDtos = specialties
                .Where(s => s.IsLeaf)
                .Select(s => SpecialtyDto.FromEntity(s))
                .ToList();

            return Result.Success(leafDtos);
        }

        if (request.Tree)
        {
            var presentIds = specialties.Select(s => s.Id).ToHashSet();
            var childrenLookup = specialties
                .Where(s => s.ParentSpecialtyId.HasValue && presentIds.Contains(s.ParentSpecialtyId.Value))
                .ToLookup(s => s.ParentSpecialtyId!.Value);

            IReadOnlyList<SpecialtyDto> treeDtos = specialties
                .Where(s => !s.ParentSpecialtyId.HasValue || !presentIds.Contains(s.ParentSpecialtyId.Value))
                .Select(root => SpecialtyDto.FromEntity(
                    root,
                    childrenLookup[root.Id]
                        .OrderBy(c => c.DisplayOrder)
                        .ThenBy(c => c.Code)
                        .Select(c => SpecialtyDto.FromEntity(c))
                        .ToList()))
                .ToList();

            return Result.Success(treeDtos);
        }

        IReadOnlyList<SpecialtyDto> flatDtos = specialties
            .Select(s => SpecialtyDto.FromEntity(s))
            .ToList();

        return Result.Success(flatDtos);
    }
}
