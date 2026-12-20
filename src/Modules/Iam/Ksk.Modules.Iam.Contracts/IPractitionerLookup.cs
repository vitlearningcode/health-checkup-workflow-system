namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Cross-module lookup contract for resolving practitioner metadata without direct DbContext sharing.
/// </summary>
public interface IPractitionerLookup
{
    Task<PractitionerLookupDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, PractitionerLookupDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
}
