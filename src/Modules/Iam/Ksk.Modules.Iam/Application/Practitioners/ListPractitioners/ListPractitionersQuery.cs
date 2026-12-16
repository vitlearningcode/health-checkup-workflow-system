using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.ListPractitioners;

public sealed record ListPractitionersQuery(
    bool? ActiveOnly = null,
    bool? CanConcludeKsk = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<PractitionerDto>>>;
