using Ksk.Modules.Iam.Infrastructure.Security;

namespace Ksk.UnitTests.Iam;

public sealed class Argon2PasswordHasherTests
{
    private readonly Argon2PasswordHasher _hasher = new();

    [Theory]
    [InlineData("admin", "$argon2id$v=19$m=19456,t=2,p=1$G0TR5hiv2aMIKyGqG3SMYg$Xcr8FRYfjqT1uvnGl4F3iHLdQoPfQW+KWzhfRikvnic")]
    [InlineData("letan01", "$argon2id$v=19$m=19456,t=2,p=1$9M6SA5NQfBAFHMsegWIOQw$TbAgAxzj24jUvOeLIQwr3sxKfyMZapk+AEVNGVgp0Os")]
    [InlineData("thungan01", "$argon2id$v=19$m=19456,t=2,p=1$P2xZtnS/QzOj9+rzBMiOZw$Z2SLmqsXRSQYQBg+kD+jZPxmLRP6QjJJlibBj+YghEE")]
    [InlineData("dieuduong01", "$argon2id$v=19$m=19456,t=2,p=1$oVUT69/T+fuGKF+UNfzocw$SNK1AFvGIODz4gYHyp5FY61/WCTOS4Ll0g+ZStrK1+0")]
    [InlineData("bs.noi01", "$argon2id$v=19$m=19456,t=2,p=1$9eeT80S40Jm5pIH+SYWpZA$QvmLNP/sh2RrwExESoMPSmR+cv5hMSvjJ74YJOqDDgI")]
    [InlineData("bs.ngoai01", "$argon2id$v=19$m=19456,t=2,p=1$MYfl2bIcUVtcST+xWxmwFg$ASRZ8THDvX1D2yfg1Zkx3xQ53b1Db7W664kRW4TcelY")]
    [InlineData("bs.san01", "$argon2id$v=19$m=19456,t=2,p=1$TaRNfbCSUfRcXg1utSniOQ$JZbwu2oc2L/QuAyD/VyNiyA6OiiBJasx30TjE3559T8")]
    [InlineData("bs.lienck01", "$argon2id$v=19$m=19456,t=2,p=1$pn7FGn3S4tMOcQ+DNLbCpQ$ZF6jy77PMzJwXj8oEBC4YR0ZwWxdaevh1M9XtawdUsI")]
    [InlineData("cls.khoa01", "$argon2id$v=19$m=19456,t=2,p=1$08ZIXZrd6FdAyqcw64OMkQ$+020rB+Lm2QxYbHvO5W8lse9hAjQjMFElxkOsGubAvs")]
    public void Verify_ShouldReturnTrue_ForAllSeedDataAccounts(string username, string seedHash)
    {
        var isValid = _hasher.Verify(seedHash, "Ksk@2026!");

        Assert.True(isValid, $"Expected Argon2id verification to succeed for seeded user '{username}'.");
    }

    [Fact]
    public void Verify_ShouldReturnFalse_WhenPasswordIsWrong()
    {
        const string bsNoiSeedHash = "$argon2id$v=19$m=19456,t=2,p=1$9eeT80S40Jm5pIH+SYWpZA$QvmLNP/sh2RrwExESoMPSmR+cv5hMSvjJ74YJOqDDgI";

        var isValid = _hasher.Verify(bsNoiSeedHash, "WrongPassword!");

        Assert.False(isValid);
    }

    [Fact]
    public void Hash_ShouldProduceSeedCompatiblePhcFormat_AndVerifySuccessfully()
    {
        var hash = _hasher.Hash("Ksk@2026!");

        Assert.StartsWith("$argon2id$v=19$m=19456,t=2,p=1$", hash, StringComparison.Ordinal);
        Assert.True(_hasher.Verify(hash, "Ksk@2026!"));
        Assert.False(_hasher.Verify(hash, "Another@2026!"));
    }
}
