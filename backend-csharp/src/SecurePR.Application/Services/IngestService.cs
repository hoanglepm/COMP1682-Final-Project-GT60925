using System.Text.Json;
using SecurePR.Core;
using SecurePR.Core.Models;
using SecurePR.Infrastructure.GitHub;
using SecurePR.Infrastructure.Persistence;
using SecurePR.Application.Queue;

namespace SecurePR.Application.Services;

public class IngestService(AppSettings settings, JobStore jobStore, IQueue queue)
{
    public static (string Owner, string Repo, int PrNumber, string HeadSha) ValidateGithubPayload(JsonElement payload)
    {
        var fullName = "";
        if (payload.TryGetProperty("repository", out var repoEl) &&
            repoEl.TryGetProperty("full_name", out var fnEl))
            fullName = fnEl.GetString() ?? "";

        if (!fullName.Contains('/'))
            throw new ValidationException("Missing repository.full_name");

        var parts = fullName.Split('/', 2);

        int prNumber = 0;
        if (payload.TryGetProperty("pull_request", out var prEl) && prEl.TryGetProperty("number", out var numEl))
            prNumber = numEl.GetInt32();
        else if (payload.TryGetProperty("number", out var n2))
            prNumber = n2.GetInt32();
        if (prNumber <= 0) throw new ValidationException("Missing PR number");

        string headSha = "";
        if (prEl.ValueKind == JsonValueKind.Object &&
            prEl.TryGetProperty("head", out var headEl) &&
            headEl.TryGetProperty("sha", out var shaEl))
            headSha = shaEl.GetString() ?? "";
        if (string.IsNullOrEmpty(headSha)) throw new ValidationException("Missing pull_request.head.sha");

        return (parts[0], parts[1], prNumber, headSha);
    }

    public static bool IsPullRequestClosed(JsonElement payload)
    {
        var action = "";
        var state = "";
        var merged = false;
        if (payload.TryGetProperty("action", out var a)) action = a.GetString()?.ToLowerInvariant() ?? "";
        if (payload.TryGetProperty("pull_request", out var pr))
        {
            if (pr.TryGetProperty("state", out var s)) state = s.GetString()?.ToLowerInvariant() ?? "";
            if (pr.TryGetProperty("merged", out var m)) merged = m.ValueKind == JsonValueKind.True;
        }
        return state == "closed" || action == "closed" || merged;
    }

    public async Task<int?> CreateCheckRunIfEnabledAsync(
        string token, string owner, string repo, string headSha, string mode, string apiBaseUrl)
    {
        if (!settings.StatusReportingEnabled) return null;
        var checks = new ChecksPublisher(token, apiBaseUrl);
        try
        {
            if (mode == "check_run")
                return await checks.CreateCheckRunAsync(owner, repo,
                    settings.StatusCheckName, headSha, settings.StatusDetailsUrl);
            await checks.CreateCommitStatusAsync(owner, repo, headSha,
                "pending", settings.StatusCheckName, "SecurePR AI is running", settings.StatusDetailsUrl);
            return null;
        }
        catch { return null; }
    }

    public async Task<Job> CreateJobAsync(string owner, string repo, int prNumber, string headSha,
        string token, JsonElement payload, int? checkRunId, string statusMode,
        string githubHost = "github.com", string apiBaseUrl = "https://api.github.com")
    {
        var jobId = "job_" + Guid.NewGuid().ToString("N");
        await jobStore.CreateAsync(jobId, owner, repo, prNumber, headSha, githubHost);
        var payloadDict = payload.ValueKind == JsonValueKind.Undefined
            ? new Dictionary<string, object?>()
            : JsonSerializer.Deserialize<Dictionary<string, object?>>(payload) ?? [];
        return new Job
        {
            JobId = jobId, Owner = owner, Repo = repo, PrNumber = prNumber,
            HeadSha = headSha, GitHubToken = token, GitHubHost = githubHost,
            ApiBaseUrl = apiBaseUrl, Payload = payloadDict,
            CheckRunId = checkRunId, StatusMode = statusMode
        };
    }

    public async Task EnqueueJobAsync(Job job) => await queue.EnqueueAsync(job);
}
