using SecurePR.Core.Models;

namespace SecurePR.Application.Utils;

public static class Formatters
{
    private static string FormatPolicySource(PolicySource src)
    {
        var location = $"chunk {src.ChunkIndex + 1}/{src.TotalChunks}";
        var relevance = $"relevance {src.Score:F2}";
        var header = $"> 📚 **Policy source:** `{src.Source}` — {location} · {relevance}";
        return string.IsNullOrEmpty(src.Excerpt) ? header : $"{header}\n> \"{src.Excerpt}\"";
    }

    public static string FormatInlineComment(Finding finding)
    {
        var severity = finding.Severity.ToString();
        var owasp = finding.OwaspTop102025.ToString();
        var title = string.IsNullOrEmpty(finding.Title) ? "Security Issue" : finding.Title;
        var risk = string.IsNullOrEmpty(finding.Risk) ? "Unknown risk" : finding.Risk;
        var recommendation = string.IsNullOrEmpty(finding.Recommendation) ? "Review and fix" : finding.Recommendation;

        var sources = finding.PolicySources ?? [];
        var grounding = sources.Count > 0
            ? string.Join("\n>\n", sources.Select(FormatPolicySource))
            : "_No matching internal policy — assessed from general secure-coding knowledge._";

        return $"**{severity}** `{owasp}` {title}\n\n" +
               $"**Risk:** {risk}\n\n" +
               $"**Recommendation:** {recommendation}\n\n" +
               grounding;
    }

    public static string FormatSummary(string overall, int count, bool shouldFail,
        string threshold, (string Status, List<string> CitedSources)? rag = null)
    {
        var gateStatus = shouldFail ? "FAIL" : "PASS";
        var ragLine = rag.HasValue ? FormatKnowledgeBaseLine(rag.Value.Status, rag.Value.CitedSources) : "";
        return "## SecurePR AI Review\n\n" +
               $"Overall: **{overall}**\n" +
               $"Findings: **{count}**\n" +
               $"Merge gate: **{gateStatus}** (threshold={threshold})\n" +
               ragLine;
    }

    private static string FormatKnowledgeBaseLine(string status, List<string> cited)
    {
        if (status == "ok")
        {
            return cited.Count > 0
                ? $"Knowledge base: **{cited.Count} document(s) cited** ({string.Join(", ", cited)})\n"
                : "Knowledge base: policy context retrieved, but no finding cited it\n";
        }
        var reasons = new Dictionary<string, string>
        {
            ["disabled"] = "RAG disabled",
            ["no_embedding_model"] = "unavailable (no embedding model configured)",
            ["no_documents"] = "empty (no documents ingested)",
            ["no_relevant_docs"] = "no relevant documents matched",
            ["error"] = "retrieval failed"
        };
        return $"Knowledge base: {reasons.GetValueOrDefault(status, status)}\n";
    }

    public static List<string> CollectCitedSources(IEnumerable<Finding> findings)
    {
        var seen = new LinkedList<string>();
        var set = new HashSet<string>();
        foreach (var f in findings)
            foreach (var src in f.PolicySources ?? [])
                if (set.Add(src.Source))
                    seen.AddLast(src.Source);
        return [.. seen];
    }
}
