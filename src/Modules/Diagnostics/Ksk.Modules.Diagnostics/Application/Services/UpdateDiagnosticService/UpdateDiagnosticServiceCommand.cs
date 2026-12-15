using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticService;

public sealed record UpdateDiagnosticServiceCommand(
    Guid Id,
    string ServiceCode,
    string ServiceName,
    string Category,
    string ResultDataType,
    string? Unit,
    decimal? RefMinMale,
    decimal? RefMaxMale,
    decimal? RefMinFemale,
    decimal? RefMaxFemale,
    string? RefTextNormal,
    decimal DefaultPrice,
    bool IsActive) : IRequest<Result<DiagnosticServiceDto>>;
