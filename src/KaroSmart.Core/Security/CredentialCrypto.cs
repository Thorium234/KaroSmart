using System.Security.Cryptography;
using System.Text;

namespace KaroSmart.Core.Security;

/// <summary>
/// AES-GCM encryption for locally stored remote-database credentials.
/// Key precedence: KAROSMART_MASTER_KEY environment value, configured master key,
/// then key material supplied by the data layer (random per-install key file).
/// </summary>
public static class CredentialCrypto
{
    private const int NonceLength = 12;
    private const int TagLength = 16;
    private const int KeyBytes = 32;
    private const int Pbkdf2Iterations = 100_000;

    // Compatibility diversity salt kept from the Java port; it is not a secret.
    private static readonly byte[] StaticSalt = Encoding.UTF8.GetBytes("Schaccs!DB2024#Secret");

    private static string? _configuredMasterKey;
    private static Func<string?>? _localKeyProvider;

    public static void Configure(string? configuredMasterKey, Func<string?>? localKeyProvider)
    {
        _configuredMasterKey = configuredMasterKey;
        _localKeyProvider = localKeyProvider;
    }

    public static string Encrypt(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext)) return string.Empty;
        var key = DeriveKey(ResolveMasterKey());
        using var aes = new AesGcm(key, TagLength);
        var nonce = RandomNumberGenerator.GetBytes(NonceLength);
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagLength];
        aes.Encrypt(nonce, plain, cipher, tag);
        var combined = new byte[NonceLength + TagLength + cipher.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, NonceLength);
        Buffer.BlockCopy(tag, 0, combined, NonceLength, TagLength);
        Buffer.BlockCopy(cipher, 0, combined, NonceLength + TagLength, cipher.Length);
        return Convert.ToBase64String(combined);
    }

    public static string Decrypt(string encoded)
    {
        if (string.IsNullOrEmpty(encoded)) return string.Empty;
        var combined = Convert.FromBase64String(encoded);
        if (combined.Length < NonceLength + TagLength)
            throw new InvalidOperationException("Ciphertext is too short");
        var key = DeriveKey(ResolveMasterKey());
        using var aes = new AesGcm(key, TagLength);
        var nonce = combined[..NonceLength];
        var tag = combined[NonceLength..(NonceLength + TagLength)];
        var cipher = combined[(NonceLength + TagLength)..];
        var plain = new byte[cipher.Length];
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private static string ResolveMasterKey()
    {
        var env = Environment.GetEnvironmentVariable("KAROSMART_MASTER_KEY");
        if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
        if (!string.IsNullOrWhiteSpace(_configuredMasterKey)) return _configuredMasterKey!;
        var local = _localKeyProvider?.Invoke();
        if (!string.IsNullOrWhiteSpace(local)) return local.Trim();
        // Last-resort deterministic install key; operators should configure KAROSMART_MASTER_KEY.
        return "local-installation-fallback-key";
    }

    private static byte[] DeriveKey(string material)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(material), StaticSalt,
            Pbkdf2Iterations, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(KeyBytes);
    }
}
