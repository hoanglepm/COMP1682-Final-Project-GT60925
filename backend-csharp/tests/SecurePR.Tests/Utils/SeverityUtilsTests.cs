using SecurePR.Application.Utils;
using SecurePR.Core.Models;

namespace SecurePR.Tests.Utils;

public static class SeverityUtilsTests
{
    private static Finding MakeFinding(string severity) => new()
    {
        Title = "test", Severity = severity, OwaspTop10 = "A01",
        Confidence = "HIGH", FilePath = "f.ts",
        Location = new Location(1, 1), Evidence = [], Risk = "r", Recommendation = "r"
    };

    public static void Run()
    {
        TestRunner.Run("GetMaxSeverity_EmptyList_ReturnsLow", () =>
            TestRunner.Equal("LOW", SeverityUtils.GetMaxSeverity([])));

        TestRunner.Run("GetMaxSeverity_SingleCritical", () =>
            TestRunner.Equal("CRITICAL", SeverityUtils.GetMaxSeverity([MakeFinding("CRITICAL")])));

        TestRunner.Run("GetMaxSeverity_MixedSeverities", () =>
        {
            var findings = new List<Finding> { MakeFinding("LOW"), MakeFinding("HIGH"), MakeFinding("MEDIUM") };
            TestRunner.Equal("HIGH", SeverityUtils.GetMaxSeverity(findings));
        });

        TestRunner.Run("ShouldFailGate_AboveThreshold_ReturnsTrue", () =>
            TestRunner.Assert(SeverityUtils.ShouldFailGate("HIGH", "HIGH")));

        TestRunner.Run("ShouldFailGate_BelowThreshold_ReturnsFalse", () =>
            TestRunner.Assert(!SeverityUtils.ShouldFailGate("MEDIUM", "HIGH")));

        TestRunner.Run("ShouldFailGate_CriticalAboveHigh_ReturnsTrue", () =>
            TestRunner.Assert(SeverityUtils.ShouldFailGate("CRITICAL", "HIGH")));
    }
}
