using SecurePR.Application.Pipeline.Stages;
using SecurePR.Core;
using SecurePR.Core.Models;

namespace SecurePR.Application.Pipeline;

public class PipelineOrchestrator(
    FetchDiffStage fetchDiff,
    AnalyzeStage analyze,
    AggregateStage aggregate,
    PublishStage publish)
{
    private readonly IPipelineStage[] _stages = [fetchDiff, analyze, aggregate, publish];

    public async Task<Dictionary<string, object?>> ExecuteAsync(Job job)
    {
        var context = new PipelineContext(job);
        foreach (var stage in _stages)
        {
            try { context = await stage.ExecuteAsync(context); }
            catch (Exception e)
            {
                throw new PipelineException(
                    $"Stage {stage.Name} failed: {e.Message}",
                    new() { ["jobId"] = job.JobId, ["stage"] = stage.Name });
            }
        }
        return context.Metadata;
    }
}
