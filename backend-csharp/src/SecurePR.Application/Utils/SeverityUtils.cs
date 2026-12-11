using SecurePR.Core.Models;

namespace SecurePR.Application.Utils;

public static class SeverityUtils
{
    private static readonly Dictionary<string, int> Order = new()
    {
        ["CRITICAL"] = 4, ["HIGH"] = 3, ["MEDIUM"] = 2, ["LOW"] = 1
    };

    public static string GetMaxSeverity(IEnumerable<Finding> findings)
    {
        var best = "LOW";
        foreach (var f in findings)
        {
            var sev = f.Severity ?? "LOW";
            if (Order.GetValueOrDefault(sev, 0) > Order.GetValueOrDefault(best, 0))
                best = sev;
        }
        return best;
    }

    public static bool ShouldFailGate(string overall, string threshold) =>
        Order.GetValueOrDefault(overall, 0) >= Order.GetValueOrDefault(threshold, 0);
}
