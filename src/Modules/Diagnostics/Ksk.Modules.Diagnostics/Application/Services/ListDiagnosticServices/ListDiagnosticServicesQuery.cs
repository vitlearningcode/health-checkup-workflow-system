using Ksk.Modules.Diagnostics.Application.Services.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Diagnostics.Application.Services.ListDiagnosticServices;

public sealed record ListDiagnosticServicesQuery(
    string? Category = null,
    bool? ActiveOnly = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<DiagnosticServiceDto>>>;
