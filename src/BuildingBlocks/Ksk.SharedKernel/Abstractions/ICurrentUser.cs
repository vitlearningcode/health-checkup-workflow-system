namespace Ksk.SharedKernel.Abstractions;

/// <summary>
/// Exposes the authenticated user identity, roles, and request metadata for the current execution scope.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    Guid? UserId { get; }

    string? Username { get; }

    IReadOnlyList<string> Roles { get; }

    string? IpAddress { get; }

    string? TraceId { get; }

    bool IsInRole(string role);
}
