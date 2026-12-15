using Ksk.Modules.Diagnostics.Domain.Entities;

namespace Ksk.Modules.Diagnostics.Application.Services.Dtos;

public sealed record DiagnosticServiceDto(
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
    bool IsActive)
{
    internal static DiagnosticServiceDto FromEntity(DiagnosticService entity) =>
        new(
            entity.Id,
            entity.ServiceCode,
            entity.ServiceName,
            entity.Category,
            entity.ResultDataType,
            entity.Unit,
            entity.RefMinMale,
            entity.RefMaxMale,
            entity.RefMinFemale,
            entity.RefMaxFemale,
            entity.RefTextNormal,
            entity.DefaultPrice,
            entity.IsActive);
}
