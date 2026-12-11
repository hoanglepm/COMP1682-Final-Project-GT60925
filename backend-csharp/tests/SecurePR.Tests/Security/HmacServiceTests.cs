using SecurePR.Core;
using SecurePR.Infrastructure.Security;

namespace SecurePR.Tests.Security;

public static class HmacServiceTests
{
    public static void Run()
    {
        var settings = new AppSettings { SecurePrIngestSecret = "test-secret", TokenEncryptionKey = "test-key-32-chars-long-padding!!" };
        var svc = new HmacService(settings);

        TestRunner.Run("VerifyHmac_ValidSignature_ReturnsTrue", () =>
        {
            var body = System.Text.Encoding.UTF8.GetBytes("hello world");
            var sig = svc.ComputeHmacSha256(body);
            TestRunner.Assert(svc.VerifyHmacSha256(body, $"sha256={sig}"), "Valid signature should verify");
        });

        TestRunner.Run("VerifyHmac_InvalidSignature_ReturnsFalse", () =>
        {
            var body = System.Text.Encoding.UTF8.GetBytes("hello world");
            TestRunner.Assert(!svc.VerifyHmacSha256(body, "sha256=deadbeef"), "Invalid signature should fail");
        });

        TestRunner.Run("VerifyHmac_MissingPrefix_ReturnsFalse", () =>
        {
            var body = System.Text.Encoding.UTF8.GetBytes("hello");
            TestRunner.Assert(!svc.VerifyHmacSha256(body, "nope"), "Missing sha256= prefix should fail");
        });

        TestRunner.Run("VerifyHmac_NullSignature_ReturnsFalse", () =>
        {
            var body = System.Text.Encoding.UTF8.GetBytes("hello");
            TestRunner.Assert(!svc.VerifyHmacSha256(body, null), "Null signature should fail");
        });

        TestRunner.Run("EncryptDecrypt_RoundTrip", () =>
        {
            var plain = "ghp_supersecrettoken123";
            var encrypted = svc.EncryptSecret(plain);
            var decrypted = svc.DecryptSecret(encrypted);
            TestRunner.Equal(plain, decrypted, "Decrypted value");
        });

        TestRunner.Run("EncryptDecrypt_DifferentCiphertextEachTime", () =>
        {
            var plain = "token";
            var enc1 = svc.EncryptSecret(plain);
            var enc2 = svc.EncryptSecret(plain);
            TestRunner.Assert(enc1 != enc2, "Each encryption should produce different ciphertext (random IV)");
        });
    }
}
