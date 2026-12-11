using SecurePR.Application.Utils;
using SecurePR.Core;

namespace SecurePR.Application.Pipeline.Stages;

public class AggregateStage(AppSettings settings) : IPipelineStage
{
    public string Name => "AggregateStage";

    public Task<PipelineContext> ExecuteAsync(PipelineContext context)
    {
        context.OverallSeverity = SeverityUtils.GetMaxSeverity(context.Findings);
        context.ShouldFail = SeverityUtils.ShouldFailGate(context.OverallSeverity, settings.MergeGateMinSeverity);

        var ragStatus = context.RagStatuses.Count > 0
            ? (context.RagStatuses.Contains("ok") ? "ok" : context.RagStatuses[0])
            : (string?)null;

        context.Metadata = new Dictionary<string, object?>
        {
            ["overall"] = context.OverallSeverity,
            ["should_fail"] = context.ShouldFail,
            ["count"] = context.Findings.Count,
            ["findings"] = context.Findings.Select(Formatters.ToUiFinding).ToList(),
            ["rag_status"] = ragStatus ?? "not_run",
            ["cited_sources"] = Formatters.CollectCitedSources(context.Findings)
        };
        return Task.FromResult(context);
    }
}
