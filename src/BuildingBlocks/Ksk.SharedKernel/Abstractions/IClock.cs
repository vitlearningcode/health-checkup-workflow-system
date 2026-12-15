namespace Ksk.SharedKernel.Abstractions;

/// <summary>
/// Provides deterministic access to current UTC time and local clinic business date (UTC+07:00).
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }

    DateOnly Today { get; }
}
