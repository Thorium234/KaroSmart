using System.Security.Cryptography;
using System.Text;

namespace HesabuDeskPro.Core.Security;

/// <summary>
/// Tamper-evident signing for receipts and the ledger hash chain.
/// v3: keyed HMAC-SHA256 when a key is available; v2: legacy unkeyed SHA-256.
/// The application UI surfaces <see cref="IsKeyed"/> so silent unkeyed operation
/// (a gap in the Java source) is visible to administrators.
/// </summary>
public static class IntegrityKey
{
    public const string KeyedPrefix = "v3:";
    public const string UnkeyedPrefix = "v2:";

    private static readonly object Sync = new();
    private static byte[]? _key;
    private static bool _resolved;
    private static Func<string?>? _provider;

    /// <summary>Supplies raw key material (base64 or plain text); called once lazily.</summary>
    public static void Configure(Func<string?> provider)
    {
        lock (Sync)
        {
            _provider = provider;
            _resolved = false;
            _key = null;
        }
    }

    public static bool IsKeyed => GetKey() != null;

    public static string Sign(string payload)
    {
        var key = GetKey();
        return key is null ? UnkeyedPrefix + Sha256Hex(payload) : KeyedPrefix + HmacSha256(payload, key);
    }

    public static bool Verify(string payload, string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return false;
        if (stored.StartsWith(KeyedPrefix, StringComparison.Ordinal))
        {
            var key = GetKey();
            if (key is null) return false;
            var expected = HmacSha256(payload, key);
            return FixedTimeEqualsHex(expected, stored[KeyedPrefix.Length..]);
        }
        if (stored.StartsWith(UnkeyedPrefix, StringComparison.Ordinal))
        {
            return FixedTimeEqualsHex(Sha256Hex(payload), stored[UnkeyedPrefix.Length..]);
        }
        return false;
    }

    private static byte[]? GetKey()
    {
        if (_resolved) return _key;
        lock (Sync)
        {
            if (_resolved) return _key;
            try
            {
                var raw = _provider?.Invoke();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    _key = null;
                }
                else
                {
                    _key = TryBase64Decode(raw.Trim()) ?? Encoding.UTF8.GetBytes(raw.Trim());
                }
            }
            catch
            {
                _key = null;
            }
            _resolved = true;
            return _key;
        }
    }

    private static byte[]? TryBase64Decode(string value)
    {
        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string HmacSha256(string payload, byte[] key)
    {
        using var hmac = new HMACSHA256(key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    private static string Sha256Hex(string payload)
    {
        using var sha = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(sha).ToLowerInvariant();
    }

    private static bool FixedTimeEqualsHex(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(a), Convert.FromHexString(b));

    internal static void ResetForTests()
    {
        lock (Sync)
        {
            _provider = null;
            _resolved = false;
            _key = null;
        }
    }
}
