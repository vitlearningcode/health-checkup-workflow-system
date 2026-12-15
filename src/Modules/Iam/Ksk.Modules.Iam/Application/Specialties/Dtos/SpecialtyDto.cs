using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Application.Specialties.Dtos;

public sealed record SpecialtyDto(
    Guid Id,
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    bool IsLeaf,
    decimal DefaultPrice,
    short DisplayOrder,
    bool IsActive,
    IReadOnlyList<SpecialtyDto> Children)
{
    internal static SpecialtyDto FromEntity(
        Specialty specialty,
        IReadOnlyList<SpecialtyDto>? children = null) =>
        new(
            specialty.Id,
            specialty.ParentSpecialtyId,
            specialty.Code,
            specialty.Name,
            specialty.IsLeaf,
            specialty.DefaultPrice,
            specialty.DisplayOrder,
            specialty.IsActive,
            children ?? []);
}
