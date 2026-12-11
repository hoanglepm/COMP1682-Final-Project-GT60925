using System.Text.Json;
using SecurePR.Core.Models;
using SecurePR.Infrastructure.AI;

namespace SecurePR.Application.Analyzers;

public class LlmAnalyzer(OpenAiClient openAi, string ragContext, AppSettings settings) : ISecurityAnalyzer
    where AppSettings : SecurePR.Core.AppSettings
{
    public string Name => "LlmAnalyzer";

    public async Task<List<Finding>> AnalyzeAsync(string filePath, string content)
    {
        if (string.IsNullOrEmpty(settings.OpenAiApiKey) || string.IsNullOrEmpty(settings.OpenAiModel))
            return [];

        var prompt = Prompts.FormatChunkPrompt(ragContext, $"File: {filePath}\n{content}");
        string raw;
        try { raw = await openAi.ChatCompletionJsonAsync(Prompts.SystemPrompt, prompt); }
        catch { return []; }

        try
        {
            var doc = JsonDocument.Parse(raw);
            var findingsEl = doc.RootElement.GetProperty("findings");
            var findings = new List<Finding>();
            foreach (var f in findingsEl.EnumerateArray())
            {
                var loc = f.TryGetProperty("location", out var locEl) ? locEl : default;
                var finding = new Finding
                {
                    Title = f.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "",
                    Severity = ParseEnum<Severity>(f, "severity", Severity.MEDIUM),
                    OwaspTop102025 = ParseEnum<OwaspCategory>(f, "owasp_top10_2025", OwaspCategory.A01),
                    Confidence = ParseEnum<Confidence>(f, "confidence", Confidence.MEDIUM),
                    FilePath = filePath,
                    Location = new SecurePR.Core.Models.Location(
                        loc.ValueKind == JsonValueKind.Object && loc.TryGetProperty("start_line", out var sl) ? sl.GetInt32() : 1,
                        loc.ValueKind == JsonValueKind.Object && loc.TryGetProperty("end_line", out var el) ? el.GetInt32() : 1),
                    Risk = f.TryGetProperty("risk", out var r) ? r.GetString() ?? "" : "",
                    Recommendation = f.TryGetProperty("recommendation", out var rec) ? rec.GetString() ?? "" : "",
                    SafeFixExample = f.TryGetProperty("safe_fix_example", out var sf) ? sf.GetString() : null,
                    References = f.TryGetProperty("references", out var refs)
                        ? refs.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : []
                };
                if (f.TryGetProperty("evidence", out var ev))
                    finding.Evidence = ev.EnumerateArray().Select(e => new SecurePR.Core.Models.Evidence(
                        e.TryGetProperty("line", out var ln) ? ln.GetInt32() : 1,
                        e.TryGetProperty("code", out var cd) ? cd.GetString() ?? "" : "")).ToList();
                findings.Add(finding);
            }
            return findings;
        }
        catch { return []; }
    }

    private static T ParseEnum<T>(JsonElement el, string key, T fallback) where T : struct, Enum
    {
        if (el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String)
            return Enum.TryParse<T>(v.GetString(), true, out var result) ? result : fallback;
        return fallback;
    }
}
