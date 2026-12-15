using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticServicePrice;

public sealed record UpdateDiagnosticServicePriceCommand(
    Guid Id,
    decimal DefaultPrice) : IRequest<Result<DiagnosticServiceDto>>;
