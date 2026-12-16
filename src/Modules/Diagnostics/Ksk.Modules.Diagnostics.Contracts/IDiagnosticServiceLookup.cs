namespace Ksk.Modules.Diagnostics.Contracts;

/// <summary>
/// Cross-module lookup contract for validating diagnostic services and snapshotting default prices
/// without introducing cross-schema foreign keys into <c>diagnostics</c>.
/// </summary>
public interface IDiagnosticServiceLookup
{
    Task<DiagnosticServiceLookupDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsActiveAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
