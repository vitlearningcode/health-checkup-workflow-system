using Ksk.Modules.Iam.Application.Users.Dtos;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Users.CreateUser;

internal sealed class CreateUserCommandHandler(
    IUserAccountRepository userRepository,
    IPasswordHasher passwordHasher,
    IClock clock)
    : IRequestHandler<CreateUserCommand, Result<UserAccountDto>>
{
    public async Task<Result<UserAccountDto>> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var fullName = request.FullName.Trim();
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        var roles = request.Roles
            .Select(r => r.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (await userRepository.ExistsByUsernameAsync(username, cancellationToken))
        {
            return Error.Conflict(
                "Iam.UsernameAlreadyExists",
                $"Tên đăng nhập '{username}' đã tồn tại trong hệ thống.");
        }

        if (email is not null && await userRepository.ExistsByEmailAsync(email, cancellationToken))
        {
            return Error.Conflict(
                "Iam.EmailAlreadyExists",
                $"Địa chỉ email '{email}' đã được sử dụng cho tài khoản khác.");
        }

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            PasswordHash = passwordHasher.Hash(request.Password),
            FullName = fullName,
            Email = email,
            Roles = roles,
            IsActive = request.IsActive,
            CreatedAt = clock.UtcNow
        };

        userRepository.Add(user);
        await userRepository.SaveChangesAsync(cancellationToken);

        return UserAccountDto.FromEntity(user);
    }
}
