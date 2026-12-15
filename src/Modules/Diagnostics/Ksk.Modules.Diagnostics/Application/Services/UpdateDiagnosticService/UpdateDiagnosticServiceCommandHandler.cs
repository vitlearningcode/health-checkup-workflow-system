using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticService;

internal sealed class UpdateDiagnosticServiceCommandHandler(
    IDiagnosticServiceRepository diagnosticServiceRepository)
    : IRequestHandler<UpdateDiagnosticServiceCommand, Result<DiagnosticServiceDto>>
{
    public async Task<Result<DiagnosticServiceDto>> Handle(
        UpdateDiagnosticServiceCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await diagnosticServiceRepository.GetByIdAsync(request.Id, cancellationToken);
        if (entity is null)
        {
            return Error.NotFound(
                "Diagnostics.ServiceNotFound",
                "Không tìm thấy dịch vụ cận lâm sàng.");
        }

        var code = request.ServiceCode.Trim().ToUpperInvariant();
        if (await diagnosticServiceRepository.ExistsByServiceCodeAsync(code, request.Id, cancellationToken))
        {
            return Error.Conflict(
                "Diagnostics.ServiceCodeAlreadyExists",
                $"Mã dịch vụ cận lâm sàng '{code}' đã tồn tại.");
        }

        entity.ServiceCode = code;
        entity.ServiceName = request.ServiceName.Trim();
        entity.Category = request.Category.Trim().ToUpperInvariant();
        entity.ResultDataType = request.ResultDataType.Trim().ToUpperInvariant();
        entity.Unit = string.IsNullOrWhiteSpace(request.Unit) ? null : request.Unit.Trim();
        entity.RefMinMale = request.RefMinMale;
        entity.RefMaxMale = request.RefMaxMale;
        entity.RefMinFemale = request.RefMinFemale;
        entity.RefMaxFemale = request.RefMaxFemale;
        entity.RefTextNormal = string.IsNullOrWhiteSpace(request.RefTextNormal) ? null : request.RefTextNormal.Trim();
        entity.DefaultPrice = request.DefaultPrice;
        entity.IsActive = request.IsActive;

        await diagnosticServiceRepository.SaveChangesAsync(cancellationToken);

        return DiagnosticServiceDto.FromEntity(entity);
    }
}
