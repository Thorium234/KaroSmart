using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Data.Repositories;
using HesabuDeskPro.Services;
using Xunit;

namespace HesabuDeskPro.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        _auth = new AuthService(new UserAccountRepository(), new AuditRepository());
    }

    [Fact]
    public void InitialAdminCanBeCreatedAndAuthenticated()
    {
        Assert.True(_auth.CreateInitialAdmin("admin", "Main Admin", "admin-password-123".ToCharArray()));
        var result = _auth.Authenticate("admin", "admin-password-123".ToCharArray());
        Assert.True(result.Success);
        Assert.Equal(UserRole.Admin, result.User!.Role);
    }

    [Fact]
    public void ShortPasswordRejectedByPolicy()
    {
        var (ok, error) = _auth.ValidatePolicy("short".ToCharArray(), "admin");
        Assert.False(ok);
        Assert.Contains("12", error!);
    }

    [Fact]
    public void AccountLocksAfterFiveFailedAttempts()
    {
        _auth.CreateInitialAdmin("admin", "Main Admin", "admin-password-123".ToCharArray());
        AuthResult? last = null;
        for (var i = 0; i < AuthService.MaxFailedAttempts; i++)
            last = _auth.Authenticate("admin", "wrong-password-99".ToCharArray());

        Assert.False(last!.Success);
        Assert.NotNull(last.LockedUntil);
    }

    [Fact]
    public void LastAdminCannotBeDeleted()
    {
        _auth.CreateInitialAdmin("admin", "Main Admin", "admin-password-123".ToCharArray());
        CurrentSession.SignIn("admin", "Main Admin", UserRole.Admin);
        try
        {
            Assert.Throws<AuthorizationException>(() => _auth.DeleteUser("admin"));
        }
        finally { CurrentSession.SignOut(); }
    }

    public void Dispose() => TestDb.Cleanup(_dir);
}
