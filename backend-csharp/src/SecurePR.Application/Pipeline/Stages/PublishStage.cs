using SecurePR.Application.Utils;
using SecurePR.Core;
using SecurePR.Infrastructure.GitHub;

namespace SecurePR.Application.Pipeline.Stages;

public class PublishStage(AppSettings settings) : IPipelineStage
{
    public string Name => "PublishStage";

    public async Task<PipelineContext> ExecuteAsync(PipelineContext context)
    {
        var comments = context.Findings
            .Take(settings.MaxInlineComments)
            .Select(f => (object)new
            {
                path = f.FilePath,
                body = Formatters.FormatInlineComment(f),
                line = Math.Max(f.Location?.StartLine ?? 1, 1),
                side = "RIGHT"
            }).ToList();

        var ragStatus = context.RagStatuses.Count > 0
            ? (context.RagStatuses.Contains("ok") ? "ok" : context.RagStatuses[0]) : null;
        var citedSources = Formatters.CollectCitedSources(context.Findings);
        var summary = Formatters.FormatSummary(context.OverallSeverity, context.Findings.Count,
            context.ShouldFail, settings.MergeGateMinSeverity,
            ragStatus != null ? (ragStatus, citedSources) : null);

        var publisher = new ReviewPublisher(context.Job.GitHubToken, context.Job.ApiBaseUrl);
        try
        {
            await publisher.CreateReviewAsync(context.Job.Owner, context.Job.Repo,
                context.Job.PrNumber, context.Job.HeadSha, summary, comments);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"createReview failed, falling back: {ex.Message}");
            try
            {
                await publisher.PostIssueCommentAsync(context.Job.Owner, context.Job.Repo,
                    context.Job.PrNumber, summary);
            }
            catch (Exception fbEx)
            {
                Console.Error.WriteLine($"Fallback publish also failed: {fbEx.Message}");
            }
        }

        if (settings.StatusReportingEnabled)
            await UpdateStatusAsync(context, summary);

        return context;
    }

    private async Task UpdateStatusAsync(PipelineContext context, string summary)
    {
        var checks = new ChecksPublisher(context.Job.GitHubToken, context.Job.ApiBaseUrl);
        var mode = (context.Job.StatusMode ?? settings.StatusReportingMode).ToLowerInvariant();
        var conclusion = context.ShouldFail ? "failure" : "success";
        try
        {
            if (mode == "check_run" && context.Job.CheckRunId.HasValue)
                await checks.UpdateCheckRunAsync(context.Job.Owner, context.Job.Repo,
                    context.Job.CheckRunId.Value, conclusion, summary, settings.StatusDetailsUrl);
            else
                await checks.CreateCommitStatusAsync(context.Job.Owner, context.Job.Repo,
                    context.Job.HeadSha, context.ShouldFail ? "failure" : "success",
                    settings.StatusCheckName,
                    $"SecurePR AI: {context.OverallSeverity}", settings.StatusDetailsUrl);
        }
        catch { }
    }
}
