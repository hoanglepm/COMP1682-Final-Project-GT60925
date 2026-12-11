using System.Security.Cryptography;
using System.Text;

namespace SecurePR.Infrastructure.Security;

public static class HmacService
{
    public static string ComputeHmacSha256(string secret, byte[] body)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        using var hmac = new HMACSHA256(key);
        return Convert.ToHexString(hmac.ComputeHash(body)).ToLowerInvariant();
    }

    public static bool VerifyHmacSha256(string secret, byte[] body, string? signature)
    {
        if (string.IsNullOrEmpty(signature) || !signature.StartsWith("sha256="))
            return false;
        var theirs = signature["sha256=".Length..].Trim();
        var ours = ComputeHmacSha256(secret, body);
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(ours), Convert.FromHexString(theirs));
        }
        catch { return false; }
    }

    public static string EncryptSecret(string plain, string key)
    {
        var derivedKey = DeriveKey(key);
        var iv = RandomNumberGenerator.GetBytes(12);
        var plainBytes = Encoding.UTF8.GetBytes(plain);
        var ciphertext = new byte[plainBytes.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(derivedKey, 16);
        aes.Encrypt(iv, plainBytes, ciphertext, tag);
        return $"{Convert.ToHexString(iv)}:{Convert.ToHexString(tag)}:{Convert.ToHexString(ciphertext)}";
    }

    public static string DecryptSecret(string encoded, string key)
    {
        var parts = encoded.Split(':');
        var iv = Convert.FromHexString(parts[0]);
        var tag = Convert.FromHexString(parts[1]);
        var ciphertext = Convert.FromHexString(parts[2]);
        var plain = new byte[ciphertext.Length];
        using var aes = new AesGcm(DeriveKey(key), 16);
        aes.Decrypt(iv, ciphertext, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private static byte[] DeriveKey(string password) =>
        Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            "securepr-repo-salt"u8.ToArray(),
            iterations: 1,
            HashAlgorithmName.SHA256,
            outputLength: 32);
}
