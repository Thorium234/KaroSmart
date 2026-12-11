using KaroSmart.Core.Security;
using Xunit;

namespace KaroSmart.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void CorrectPasswordVerifies()
    {
        var salt = _hasher.NewSalt();
        var hash = _hasher.Hash("strong-account-password-123".ToCharArray(), salt, PasswordHasher.DefaultIterations);
        Assert.True(_hasher.Matches("strong-account-password-123".ToCharArray(), salt, hash, PasswordHasher.DefaultIterations));
    }

    [Fact]
    public void WrongPasswordRejected()
    {
        var salt = _hasher.NewSalt();
        var hash = _hasher.Hash("strong-account-password-123".ToCharArray(), salt, PasswordHasher.DefaultIterations);
        Assert.False(_hasher.Matches("wrong-password-123456".ToCharArray(), salt, hash, PasswordHasher.DefaultIterations));
    }

    [Fact]
    public void SaltsAreUnique()
    {
        Assert.NotEqual(_hasher.NewSalt(), _hasher.NewSalt());
    }

    [Fact]
    public void DifferentPasswordsProduceDifferentHashesWithSameSalt()
    {
        var salt = _hasher.NewSalt();
        var a = _hasher.Hash("password-one-aaaa".ToCharArray(), salt, PasswordHasher.DefaultIterations);
        var b = _hasher.Hash("password-two-bbbb".ToCharArray(), salt, PasswordHasher.DefaultIterations);
        Assert.NotEqual(a, b);
    }
}
