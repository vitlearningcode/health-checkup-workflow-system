using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.ListDiagnosticServices;

internal sealed class ListDiagnosticServicesQueryHandler(
    IDiagnosticServiceRepository diagnosticServiceRepository)
    : IRequestHandler<ListDiagnosticServicesQuery, Result<IReadOnlyList<DiagnosticServiceDto>>>
{
    public async Task<Result<IReadOnlyList<DiagnosticServiceDto>>> Handle(
        ListDiagnosticServicesQuery request,
        CancellationToken cancellationToken)
    {
        var services = await diagnosticServiceRepository.ListAsync(
            request.Category,
            request.ActiveOnly,
            request.Search,
            cancellationToken);

        IReadOnlyList<DiagnosticServiceDto> dtos = services
            .Select(DiagnosticServiceDto.FromEntity)
            .ToList();

        return Result.Success(dtos);
    }
}
