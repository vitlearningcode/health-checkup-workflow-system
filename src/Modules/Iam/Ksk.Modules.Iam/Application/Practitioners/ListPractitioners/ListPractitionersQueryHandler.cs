using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.ListPractitioners;

internal sealed class ListPractitionersQueryHandler(IPractitionerRepository practitionerRepository)
    : IRequestHandler<ListPractitionersQuery, Result<IReadOnlyList<PractitionerDto>>>
{
    public async Task<Result<IReadOnlyList<PractitionerDto>>> Handle(
        ListPractitionersQuery request,
        CancellationToken cancellationToken)
    {
        var practitioners = await practitionerRepository.ListAsync(
            request.ActiveOnly,
            request.CanConcludeKsk,
            request.Search,
            cancellationToken);

        IReadOnlyList<PractitionerDto> dtos = practitioners
            .Select(PractitionerDto.FromEntity)
            .ToList();

        return Result.Success(dtos);
    }
}
