using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Application.Abstractions;

/// <summary>
/// Represents an issued JWT access token and its expiration timestamp.
/// </summary>
public sealed record JwtTokenResult(string AccessToken, DateTimeOffset ExpiresAt);

/// <summary>
/// Generates signed JWT bearer tokens for authenticated users.
/// </summary>
public interface IJwtTokenGenerator
{
    JwtTokenResult GenerateToken(UserAccount user);
}
