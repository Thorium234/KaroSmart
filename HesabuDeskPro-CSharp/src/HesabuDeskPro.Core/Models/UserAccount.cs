using HesabuDeskPro.Core.Enums;

namespace HesabuDeskPro.Core.Models;

public sealed class UserAccount
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Viewer;
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    public int Iterations { get; set; } = 600_000;
    public bool Disabled { get; set; }
    public int FailedAttempts { get; set; }
    public string? LockedUntil { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
}
