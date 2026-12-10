using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Security;
using HesabuDeskPro.Data.Repositories;

namespace HesabuDeskPro.Services;

public sealed record AuthResult(bool Success, string Message, UserAccount? User, DateTimeOffset? LockedUntil);

public sealed class AuthService
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int MinPasswordLength = 12;
    public const int MaxPasswordLength = 1024;

    private readonly UserAccountRepository _users;
    private readonly AuditRepository _audit;
    private readonly PasswordHasher _hasher = new();

    private static readonly byte[] DummySalt = new byte[PasswordHasher.SaltLength];
    private static readonly byte[] DummyHash;

    static AuthService()
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(DummySalt);
        DummyHash = new PasswordHasher().Hash("static-timing-placeholder-password", DummySalt, PasswordHasher.DefaultIterations);
    }

    public AuthService(UserAccountRepository users, AuditRepository audit)
    {
        _users = users;
        _audit = audit;
    }

    public bool HasAccounts() => _users.HasAccounts();

    public (bool Ok, string? Error) ValidatePolicy(char[] password, string username)
    {
        if (password.Length < MinPasswordLength)
            return (false, $"Password must be at least {MinPasswordLength} characters.");
        if (password.Length > MaxPasswordLength)
            return (false, "Password is too long.");
        if (!string.IsNullOrWhiteSpace(username) &&
            new string(password).Contains(username, StringComparison.OrdinalIgnoreCase))
            return (false, "Password must not contain the username.");
        return (true, null);
    }

    public bool CreateInitialAdmin(string username, string displayName, char[] password)
    {
        if (_users.HasAccounts()) return false;
        var (ok, error) = ValidatePolicy(password, username);
        if (!ok) throw new InvalidOperationException(error);

        var salt = _hasher.NewSalt();
        var hash = _hasher.Hash(password, salt, PasswordHasher.DefaultIterations);
        var created = _users.CreateInitialAdministrator(username, displayName, UserRole.Admin, salt, hash, PasswordHasher.DefaultIterations);
        if (created)
            _audit.Log(new AuditEntry { Actor = username, Action = "ADMIN_CREATED", Detail = "Initial administrator account created", Category = "SECURITY" });
        PasswordHasher.Clear(password);
        return created;
    }

    public bool CreateUser(string username, string displayName, UserRole role, char[] password)
    {
        RoleGuard.RequireAdministrator();
        var (ok, error) = ValidatePolicy(password, username);
        if (!ok) throw new InvalidOperationException(error);

        var salt = _hasher.NewSalt();
        var hash = _hasher.Hash(password, salt, PasswordHasher.DefaultIterations);
        var created = _users.CreateUser(username, displayName, role, salt, hash, PasswordHasher.DefaultIterations);
        if (created)
            _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "USER_CREATED", Detail = $"{username} ({role})", Category = "SECURITY" });
        PasswordHasher.Clear(password);
        return created;
    }

    public AuthResult Authenticate(string username, char[] password)
    {
        var account = _users.FindByUsername(username);
        if (account is null)
        {
            // Perform a dummy verification to reduce username enumeration timing signals.
            _hasher.Matches(password, DummySalt, DummyHash, PasswordHasher.DefaultIterations);
            PasswordHasher.Clear(password);
            return new AuthResult(false, "Invalid username or password.", null, null);
        }

        if (account.Disabled)
        {
            _audit.Log(new AuditEntry { Actor = username, Action = "LOGIN_DISABLED", Detail = "Sign-in attempted on disabled account", Category = "SECURITY" });
            return new AuthResult(false, "This account is disabled. Contact an administrator.", account, null);
        }

        if (!string.IsNullOrWhiteSpace(account.LockedUntil) &&
            DateTimeOffset.TryParse(account.LockedUntil, out var lockedUntil) &&
            lockedUntil > DateTimeOffset.UtcNow)
        {
            return new AuthResult(false, $"Account locked until {lockedUntil:u}.", account, lockedUntil);
        }

        var iterations = Math.Clamp(account.Iterations, PasswordHasher.MinIterations, PasswordHasher.MaxIterations);
        var valid = _hasher.Matches(password, account.Salt, account.PasswordHash, iterations);
        PasswordHasher.Clear(password);

        if (!valid)
        {
            _users.RecordFailure(username, MaxFailedAttempts,
                DateTimeOffset.UtcNow.Add(LockoutDuration).ToString("O"));
            _audit.Log(new AuditEntry { Actor = username, Action = "LOGIN_FAILURE", Detail = $"Failed attempt {account.FailedAttempts + 1}", Category = "SECURITY" });
            var after = _users.FindByUsername(username);
            if (after?.FailedAttempts >= MaxFailedAttempts)
                return new AuthResult(false, $"Too many attempts. Account locked for {LockoutDuration.TotalMinutes} minutes.", after, DateTimeOffset.UtcNow.Add(LockoutDuration));
            return new AuthResult(false, "Invalid username or password.", after, null);
        }

        _users.RecordSuccess(username);
        _audit.Log(new AuditEntry { Actor = username, Action = "LOGIN_SUCCESS", Detail = "Signed in", Category = "SECURITY" });
        account.LastLoginAt = DateTimeOffset.UtcNow;
        return new AuthResult(true, "Welcome.", account, null);
    }

    public bool ResetPassword(string username, char[] newPassword)
    {
        RoleGuard.RequireAdministrator();
        var account = _users.FindByUsername(username);
        if (account is null) return false;
        var (ok, error) = ValidatePolicy(newPassword, username);
        if (!ok) throw new InvalidOperationException(error);

        var salt = _hasher.NewSalt();
        var hash = _hasher.Hash(newPassword, salt, PasswordHasher.DefaultIterations);
        var updated = _users.UpdatePassword(username, salt, hash, PasswordHasher.DefaultIterations);
        if (updated)
            _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PASSWORD_RESET", Detail = $"Password reset for {username}", Category = "SECURITY" });
        PasswordHasher.Clear(newPassword);
        return updated;
    }

    public bool ChangeOwnPassword(char[] oldPassword, char[] newPassword)
    {
        RoleGuard.RequireAuthenticated();
        var account = _users.FindByUsername(CurrentSession.Username) ?? throw new InvalidOperationException("Session account not found.");
        var oldValid = _hasher.Matches(oldPassword, account.Salt, account.PasswordHash, account.Iterations);
        PasswordHasher.Clear(oldPassword);
        if (!oldValid) throw new AuthorizationException("Current password is incorrect.");

        var (ok, error) = ValidatePolicy(newPassword, CurrentSession.Username);
        if (!ok) throw new InvalidOperationException(error);

        var salt = _hasher.NewSalt();
        var hash = _hasher.Hash(newPassword, salt, PasswordHasher.DefaultIterations);
        var updated = _users.UpdatePassword(account.Username, salt, hash, PasswordHasher.DefaultIterations);
        if (updated)
            _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PASSWORD_CHANGED", Detail = "Own password changed", Category = "SECURITY" });
        PasswordHasher.Clear(newPassword);
        return updated;
    }

    public bool SetDisabled(string username, bool disabled)
    {
        RoleGuard.RequireAdministrator();
        var target = _users.FindByUsername(username) ?? throw new InvalidOperationException("User not found.");
        if (disabled && target.Role == UserRole.Admin && _users.CountActiveAdmins() <= 1)
            throw new AuthorizationException("The last active administrator cannot be disabled.");
        var updated = _users.SetDisabled(username, disabled);
        if (updated)
            _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = disabled ? "USER_DISABLED" : "USER_ENABLED", Detail = username, Category = "SECURITY" });
        return updated;
    }

    public bool DeleteUser(string username)
    {
        RoleGuard.RequireAdministrator();
        var target = _users.FindByUsername(username) ?? throw new InvalidOperationException("User not found.");
        if (target.Role == UserRole.Admin && _users.CountActiveAdmins() <= 1)
            throw new AuthorizationException("The last active administrator cannot be deleted.");
        var deleted = _users.Delete(username);
        if (deleted)
            _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "USER_DELETED", Detail = username, Category = "SECURITY" });
        return deleted;
    }

    public List<UserAccount> ListUsers() => _users.ListAll();
}
