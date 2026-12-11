using SecurePR.Application.Analyzers;
using SecurePR.Application.Services;
using SecurePR.Core;
using SecurePR.Infrastructure.AI;

namespace SecurePR.Application.Pipeline.Stages;

public class AnalyzeStage(AppSettings settings, OpenAiClient openAi, RagService ragService) : IPipelineStage
{
    public string Name => "AnalyzeStage";

    public async Task<PipelineContext> ExecuteAsync(PipelineContext context)
    {
        foreach (var fileItem in context.Files)
        {
            var path = fileItem.TryGetValue("filename", out var fn) ? fn?.ToString() ?? "" : "";
            var patch = fileItem.TryGetValue("patch", out var p) ? p?.ToString() ?? "" : "";
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(patch)) continue;

            var (ragContext, ragStatus) = await ragService.RetrieveAsync([path, patch]);
            context.RagStatuses.Add(ragStatus);

            var analyzers = new List<ISecurityAnalyzer> { new RuleBasedAnalyzer() };
            if (!string.IsNullOrEmpty(settings.OpenAiApiKey))
                analyzers.Add(new LlmAnalyzer(openAi, ragContext, settings));

            foreach (var analyzer in analyzers)
            {
                var findings = await analyzer.AnalyzeAsync(path, patch);
                context.Findings.AddRange(findings);
            }
        }
        return context;
    }
}
