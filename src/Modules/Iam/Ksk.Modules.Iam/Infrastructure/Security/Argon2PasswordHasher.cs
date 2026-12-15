using System.Security.Cryptography;
using System.Text;
using Isopoh.Cryptography.Argon2;
using Ksk.SharedKernel.Abstractions;

namespace Ksk.Modules.Iam.Infrastructure.Security;

/// <summary>
/// Argon2id password hasher aligned with the OWASP PHC parameters used in <c>database/02_seed_mau03.sql</c>:
/// <c>$argon2id$v=19$m=19456,t=2,p=1$...</c> (16-byte random salt, 32-byte hash).
/// </summary>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int MemoryCostKiB = 19456;
    private const int TimeCost = 2;
    private const int Parallelism = 1;
    private const int SaltLengthBytes = 16;
    private const int HashLengthBytes = 32;

    public string Hash(string plainPassword)
    {
        ArgumentException.ThrowIfNullOrEmpty(plainPassword);

        var config = new Argon2Config
        {
            Type = Argon2Type.HybridAddressing,
            Version = Argon2Version.Nineteen,
            MemoryCost = MemoryCostKiB,
            TimeCost = TimeCost,
            Lanes = Parallelism,
            Threads = Parallelism,
            HashLength = HashLengthBytes,
            Salt = RandomNumberGenerator.GetBytes(SaltLengthBytes),
            Password = Encoding.UTF8.GetBytes(plainPassword),
            ClearPassword = true
        };

        return Argon2.Hash(config);
    }

    public bool Verify(string passwordHash, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrEmpty(plainPassword))
        {
            return false;
        }

        return Argon2.Verify(passwordHash, plainPassword);
    }
}
