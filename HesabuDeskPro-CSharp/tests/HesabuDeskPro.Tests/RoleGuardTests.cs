using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Services;
using Xunit;

namespace HesabuDeskPro.Tests;

public class RoleGuardTests
{
    [Fact]
    public void UnauthenticatedRequestIsRejected()
    {
        CurrentSession.SignOut();
        Assert.Throws<AuthorizationException>(() => RoleGuard.RequireDataEntry());
    }

    [Fact]
    public void ViewerCannotEnterData()
    {
        CurrentSession.SignIn("viewer1", "Viewer", UserRole.Viewer);
        try
        {
            Assert.Throws<AuthorizationException>(() => RoleGuard.RequireDataEntry());
            Assert.Throws<AuthorizationException>(() => RoleGuard.RequireFinanceAdmin());
        }
        finally { CurrentSession.SignOut(); }
    }

    [Fact]
    public void ClerkCanEnterDataButNotFinanceAdmin()
    {
        CurrentSession.SignIn("clerk1", "Clerk", UserRole.Clerk);
        try
        {
            RoleGuard.RequireDataEntry();
            Assert.Throws<AuthorizationException>(() => RoleGuard.RequireFinanceAdmin());
        }
        finally { CurrentSession.SignOut(); }
    }

    [Fact]
    public void BursarPassesFinanceAdmin()
    {
        CurrentSession.SignIn("bursar1", "Bursar", UserRole.Bursar);
        try { RoleGuard.RequireFinanceAdmin(); }
        finally { CurrentSession.SignOut(); }
    }
}
