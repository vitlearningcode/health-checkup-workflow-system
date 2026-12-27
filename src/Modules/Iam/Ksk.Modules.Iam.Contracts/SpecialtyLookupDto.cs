namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Cross-module read-only projection of <c>iam.specialties</c>.
/// </summary>
public sealed record SpecialtyLookupDto(
    Guid Id,
    Guid? ParentSpecialtyId,
    string Code,
    string Name,
    bool IsLeaf,
    decimal DefaultPrice,
    bool IsActive,
    int DisplayOrder = 0);
