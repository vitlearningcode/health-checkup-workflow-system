namespace Ksk.Modules.Iam.Domain.Entities;

/// <summary>
/// Maps to <c>iam.user_accounts</c>.
/// </summary>
public sealed class UserAccount
{
    public Guid Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string[] Roles { get; set; } = [];

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public Practitioner? Practitioner { get; set; }
}
