using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.CreateDiagnosticService;

internal sealed class CreateDiagnosticServiceCommandHandler(
    IDiagnosticServiceRepository diagnosticServiceRepository)
    : IRequestHandler<CreateDiagnosticServiceCommand, Result<DiagnosticServiceDto>>
{
    public async Task<Result<DiagnosticServiceDto>> Handle(
        CreateDiagnosticServiceCommand request,
        CancellationToken cancellationToken)
    {
        var code = request.ServiceCode.Trim().ToUpperInvariant();

        if (await diagnosticServiceRepository.ExistsByServiceCodeAsync(code, null, cancellationToken))
        {
            return Error.Conflict(
                "Diagnostics.ServiceCodeAlreadyExists",
                $"Mã dịch vụ cận lâm sàng '{code}' đã tồn tại.");
        }

        var entity = new DiagnosticService
        {
            Id = Guid.NewGuid(),
            ServiceCode = code,
            ServiceName = request.ServiceName.Trim(),
            Category = request.Category.Trim().ToUpperInvariant(),
            ResultDataType = request.ResultDataType.Trim().ToUpperInvariant(),
            Unit = string.IsNullOrWhiteSpace(request.Unit) ? null : request.Unit.Trim(),
            RefMinMale = request.RefMinMale,
            RefMaxMale = request.RefMaxMale,
            RefMinFemale = request.RefMinFemale,
            RefMaxFemale = request.RefMaxFemale,
            RefTextNormal = string.IsNullOrWhiteSpace(request.RefTextNormal) ? null : request.RefTextNormal.Trim(),
            DefaultPrice = request.DefaultPrice,
            IsActive = request.IsActive
        };

        diagnosticServiceRepository.Add(entity);
        await diagnosticServiceRepository.SaveChangesAsync(cancellationToken);

        return DiagnosticServiceDto.FromEntity(entity);
    }
}
