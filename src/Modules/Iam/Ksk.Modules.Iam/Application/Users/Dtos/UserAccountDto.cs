using Ksk.Modules.Iam.Domain.Entities;

namespace Ksk.Modules.Iam.Application.Users.Dtos;

public sealed record UserAccountDto(
    Guid Id,
    string Username,
    string FullName,
    string? Email,
    IReadOnlyList<string> Roles,
    bool IsActive,
    DateTimeOffset CreatedAt,
    Guid? PractitionerId,
    string? PractitionerCode)
{
    internal static UserAccountDto FromEntity(UserAccount user) =>
        new(
            user.Id,
            user.Username,
            user.FullName,
            user.Email,
            user.Roles,
            user.IsActive,
            user.CreatedAt,
            user.Practitioner?.Id,
            user.Practitioner?.PractitionerCode);
}
