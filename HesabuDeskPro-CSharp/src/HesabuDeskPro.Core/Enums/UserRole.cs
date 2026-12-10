namespace HesabuDeskPro.Core.Enums;

public enum UserRole
{
    Admin,
    Principal,
    Bursar,
    Clerk,
    Viewer
}

public static class UserRoles
{
    public static string Canonical(UserRole role) => role.ToString().ToUpperInvariant();

    public static UserRole Parse(string? raw) => raw?.Trim().ToUpperInvariant() switch
    {
        "ADMIN" => UserRole.Admin,
        "PRINCIPAL" => UserRole.Principal,
        "BURSAR" => UserRole.Bursar,
        "CLERK" => UserRole.Clerk,
        "VIEWER" => UserRole.Viewer,
        _ => UserRole.Viewer
    };
}
