using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticServicePrice;

internal sealed class UpdateDiagnosticServicePriceCommandHandler(
    IDiagnosticServiceRepository diagnosticServiceRepository)
    : IRequestHandler<UpdateDiagnosticServicePriceCommand, Result<DiagnosticServiceDto>>
{
    public async Task<Result<DiagnosticServiceDto>> Handle(
        UpdateDiagnosticServicePriceCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await diagnosticServiceRepository.GetByIdAsync(request.Id, cancellationToken);
        if (entity is null)
        {
            return Error.NotFound(
                "Diagnostics.ServiceNotFound",
                "Không tìm thấy dịch vụ cận lâm sàng.");
        }

        entity.DefaultPrice = request.DefaultPrice;
        await diagnosticServiceRepository.SaveChangesAsync(cancellationToken);

        return DiagnosticServiceDto.FromEntity(entity);
    }
}
