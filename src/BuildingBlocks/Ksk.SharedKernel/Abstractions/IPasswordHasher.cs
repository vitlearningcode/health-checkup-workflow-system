namespace Ksk.SharedKernel.Abstractions;

/// <summary>
/// Abstracts password hashing and verification (Argon2id PHC standard).
/// </summary>
public interface IPasswordHasher
{
    string Hash(string plainPassword);

    bool Verify(string passwordHash, string plainPassword);
}
