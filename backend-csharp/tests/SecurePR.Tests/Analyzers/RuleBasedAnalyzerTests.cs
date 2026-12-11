using SecurePR.Application.Analyzers;

namespace SecurePR.Tests.Analyzers;

public static class RuleBasedAnalyzerTests
{
    public static void Run()
    {
        var analyzer = new RuleBasedAnalyzer();

        TestRunner.Run("DetectsHardcodedApiKey", () =>
        {
            var findings = analyzer.Analyze("config.ts", "const api_key = 'AKIAIOSFODNN7EXAMPLE';");
            TestRunner.Assert(findings.Count > 0, "Should detect hardcoded API key");
            TestRunner.Equal("HIGH", findings[0].Severity, "Severity");
            TestRunner.Equal("A02", findings[0].OwaspTop10, "OWASP category");
        });

        TestRunner.Run("DetectsPrivateKey", () =>
        {
            var findings = analyzer.Analyze("key.pem", "-----BEGIN RSA PRIVATE KEY-----\nMIIEo...");
            TestRunner.Assert(findings.Count > 0, "Should detect private key");
        });

        TestRunner.Run("CleanCode_NoFindings", () =>
        {
            var findings = analyzer.Analyze("app.ts", "const name = process.env.API_KEY;");
            TestRunner.Equal(0, findings.Count, "Finding count");
        });

        TestRunner.Run("GetName_ReturnsExpected", () =>
        {
            TestRunner.Equal("RuleBasedAnalyzer", analyzer.GetName());
        });
    }
}
