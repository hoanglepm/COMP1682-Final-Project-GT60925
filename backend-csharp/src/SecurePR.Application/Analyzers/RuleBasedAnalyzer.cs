using System.Text.RegularExpressions;
using SecurePR.Core.Models;

namespace SecurePR.Application.Analyzers;

public class RuleBasedAnalyzer : ISecurityAnalyzer
{
    public string Name => "RuleBasedAnalyzer";

    private static readonly Regex[] SecretPatterns =
    [
        new(@"(?:api[_-]?key|secret|token)\s*[:=]\s*['""][A-Za-z0-9_\-]{12,}['""]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"-----BEGIN (RSA|EC|OPENSSH) PRIVATE KEY-----",
            RegexOptions.IgnoreCase | RegexOptions.Compiled)
    ];

    public Task<List<Finding>> AnalyzeAsync(string filePath, string content)
    {
        var findings = new List<Finding>();
        foreach (var pattern in SecretPatterns)
        {
            var match = pattern.Match(content);
            if (match.Success)
            {
                findings.Add(new Finding
                {
                    Title = "Possible hardcoded secret",
                    Severity = Severity.HIGH,
                    OwaspTop102025 = OwaspCategory.A02,
                    Confidence = Confidence.MEDIUM,
                    FilePath = filePath,
                    Location = new Location(1, 1),
                    Evidence = [new Evidence(1, match.Value[..Math.Min(200, match.Value.Length)])],
                    Risk = "Hardcoded secrets can lead to unauthorized access if leaked.",
                    Recommendation = "Remove secret from code; use secret manager/env vars and rotate keys.",
                    References = ["OWASP Top 10:2025"]
                });
            }
        }
        return Task.FromResult(findings);
    }
}
