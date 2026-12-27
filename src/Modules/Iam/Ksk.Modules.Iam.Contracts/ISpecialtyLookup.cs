namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Cross-module lookup contract for validating 2-level specialty hierarchy, leaf active status,
/// and resolving specialty names/default prices without direct cross-module DbContext access.
/// </summary>
public interface ISpecialtyLookup
{
    Task<SpecialtyLookupDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<bool> IsLeafActiveAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(
        CancellationToken cancellationToken = default);
}
