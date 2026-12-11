using SecurePR.Application.Utils;
using SecurePR.Core.Models;

namespace SecurePR.Tests.Utils;

public static class FormattersTests
{
    private static Finding MakeFinding(string severity = "HIGH", List<PolicySource>? sources = null) => new()
    {
        Title = "SQL injection", Severity = severity, OwaspTop10 = "A03",
        Confidence = "HIGH", FilePath = "src/db.ts",
        Location = new Location(4, 6), Evidence = [],
        Risk = "Untrusted input concatenated into a query",
        Recommendation = "Use parameterized queries",
        PolicySources = sources
    };

    public static void Run()
    {
        TestRunner.Run("FormatInlineComment_NoPolicySources_ShowsNoCitationMessage", () =>
        {
            var body = Formatters.FormatInlineComment(MakeFinding());
            TestRunner.Contains("No matching internal policy", body);
        });

        TestRunner.Run("FormatInlineComment_WithPolicySource_ShowsSource", () =>
        {
            var sources = new List<PolicySource>
            {
                new("secure-coding.pdf", 2, 12, 0.71f, "All DB access must use parameterized queries.")
            };
            var body = Formatters.FormatInlineComment(MakeFinding(sources: sources));
            TestRunner.Contains("secure-coding.pdf", body);
            TestRunner.Contains("chunk 3/12", body);
        });

        TestRunner.Run("FormatSummary_ContainsOverallAndGate", () =>
        {
            var summary = Formatters.FormatSummary("HIGH", 3, true, "HIGH");
            TestRunner.Contains("HIGH", summary);
            TestRunner.Contains("FAIL", summary);
            TestRunner.Contains("3", summary);
        });

        TestRunner.Run("FormatSummary_PassGate", () =>
        {
            var summary = Formatters.FormatSummary("LOW", 0, false, "HIGH");
            TestRunner.Contains("PASS", summary);
        });

        TestRunner.Run("CollectCitedSources_DeduplicatesAndOrders", () =>
        {
            var src1 = new PolicySource("doc-a.pdf", 0, 1, 0.9f, "");
            var src2 = new PolicySource("doc-b.pdf", 0, 1, 0.8f, "");
            var findings = new List<Finding>
            {
                MakeFinding(sources: [src1]),
                MakeFinding(sources: [src2, src1]),
                MakeFinding()
            };
            var cited = Formatters.CollectCitedSources(findings);
            TestRunner.Equal(2, cited.Count, "Distinct source count");
            TestRunner.Equal("doc-a.pdf", cited[0]);
            TestRunner.Equal("doc-b.pdf", cited[1]);
        });
    }
}
