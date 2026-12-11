using ElectronicsStore.Core.Security;
using Xunit;

namespace ElectronicsStore.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ReturnsDifferentSalts_ForSamePassword()
    {
        var first = _hasher.Hash("Secret123!");
        var second = _hasher.Hash("Secret123!");

        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForCorrectPassword()
    {
        var (hash, salt) = _hasher.Hash("Secret123!");

        Assert.True(_hasher.Verify("Secret123!", hash, salt));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForWrongPassword()
    {
        var (hash, salt) = _hasher.Hash("Secret123!");

        Assert.False(_hasher.Verify("secret123!", hash, salt));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForBrokenHash()
    {
        Assert.False(_hasher.Verify("Secret123!", "not-base64", "not-base64"));
    }
}
