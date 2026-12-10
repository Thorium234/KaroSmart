using System.Security.Cryptography;
using System.Text;

namespace HesabuDeskPro.Core.Security;

/// <summary>
/// PBKDF2-HMAC-SHA256 password hashing. Ported from service/auth/PasswordHasher.java.
/// 600,000 iterations, 16-byte random salt, 32-byte hash, constant-time comparison.
/// </summary>
public sealed class PasswordHasher
{
    public const int SaltLength = 16;
    public const int HashLengthBytes = 32;
    public const int DefaultIterations = 600_000;
    public const int MinIterations = 100_000;
    public const int MaxIterations = 2_000_000;

    private static readonly RandomNumberGenerator Rng = RandomNumberGenerator.Create();

    public byte[] NewSalt()
    {
        var salt = new byte[SaltLength];
        Rng.GetBytes(salt);
        return salt;
    }

    public byte[] Hash(char[] password, byte[] salt, int iterations)
    {
        var bytes = Encoding.UTF8.GetBytes(new string(password));
        using var pbkdf2 = new Rfc2898DeriveBytes(bytes, salt, iterations, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(HashLengthBytes);
    }

    public bool Matches(char[] password, byte[] salt, byte[] expectedHash, int iterations)
    {
        var actual = Hash(password, salt, iterations);
        try
        {
            return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
        }
        finally
        {
            Array.Clear(actual);
        }
    }

    public static void Clear(char[]? value)
    {
        if (value is null) return;
        Array.Clear(value);
    }
}
