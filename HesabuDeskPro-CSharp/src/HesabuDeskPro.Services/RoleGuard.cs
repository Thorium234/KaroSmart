using HesabuDeskPro.Core.Enums;

namespace HesabuDeskPro.Services;

/// <summary>Thread-static-ish session state set by the WPF shell after login.</summary>
public static class CurrentSession
{
    public static string Username { get; private set; } = "";
    public static string DisplayName { get; private set; } = "";
    public static UserRole Role { get; private set; } = UserRole.Viewer;
    public static bool IsAuthenticated => !string.IsNullOrWhiteSpace(Username);

    public static void SignIn(string username, string displayName, UserRole role)
    {
        Username = username;
        DisplayName = displayName;
        Role = role;
    }

    public static void SignOut()
    {
        Username = "";
        DisplayName = "";
        Role = UserRole.Viewer;
    }
}

public sealed class AuthorizationException : InvalidOperationException
{
    public AuthorizationException(string message) : base(message) { }
}

/// <summary>
/// Service-layer role guard. Applied at every privileged write entry point,
/// including payroll posting and voucher approval (closes gaps found in the Java review).
/// </summary>
public static class RoleGuard
{
    public static void RequireAuthenticated()
    {
        if (!CurrentSession.IsAuthenticated)
            throw new AuthorizationException("You must be signed in.");
    }

    public static void RequireAdministrator()
    {
        RequireAuthenticated();
        if (CurrentSession.Role != UserRole.Admin)
            throw new AuthorizationException("Administrator role is required for this operation.");
    }

    public static void RequireFinanceAdmin()
    {
        RequireAuthenticated();
        if (CurrentSession.Role is not (UserRole.Admin or UserRole.Principal or UserRole.Bursar))
            throw new AuthorizationException("Bursar, Principal or Administrator role is required.");
    }

    public static void RequireDataEntry()
    {
        RequireAuthenticated();
        if (CurrentSession.Role is UserRole.Viewer)
            throw new AuthorizationException("Viewer accounts are read-only.");
    }

    /// <summary>Receipt capture: data-entry staff may record receipts; posting to ledger remains finance-admin.</summary>
    public static void RequireReceiptCreation() => RequireDataEntry();

    public static bool IsPermitted(Func<UserRole, bool> predicate) =>
        CurrentSession.IsAuthenticated && predicate(CurrentSession.Role);
}
