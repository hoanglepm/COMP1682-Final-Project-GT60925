using System.Text.Json;

namespace SecurePR.Infrastructure.GitHub;

public class ChecksPublisher(string token, string apiBaseUrl)
{
    private readonly GitHubApiClient _client = new(token, apiBaseUrl);

    public async Task<int> CreateCheckRunAsync(string owner, string repo,
        string name, string headSha, string? detailsUrl)
    {
        var payload = new Dictionary<string, object?>
        {
            ["name"] = name,
            ["head_sha"] = headSha,
            ["status"] = "in_progress",
            ["output"] = new { title = name, summary = "SecurePR AI is running." }
        };
        if (detailsUrl != null) payload["details_url"] = detailsUrl;
        var r = await _client.PostAsync($"/repos/{owner}/{repo}/check-runs", payload);
        return r.GetProperty("id").GetInt32();
    }

    public async Task UpdateCheckRunAsync(string owner, string repo, int checkRunId,
        string conclusion, string summary, string? detailsUrl)
    {
        var payload = new Dictionary<string, object?>
        {
            ["status"] = "completed",
            ["conclusion"] = conclusion,
            ["output"] = new { title = "SecurePR AI", summary }
        };
        if (detailsUrl != null) payload["details_url"] = detailsUrl;
        await _client.PatchAsync($"/repos/{owner}/{repo}/check-runs/{checkRunId}", payload);
    }

    public async Task CreateCommitStatusAsync(string owner, string repo, string sha,
        string state, string context, string? description, string? targetUrl)
    {
        var payload = new Dictionary<string, object?> { ["state"] = state, ["context"] = context };
        if (description != null) payload["description"] = description;
        if (targetUrl != null) payload["target_url"] = targetUrl;
        await _client.PostAsync($"/repos/{owner}/{repo}/statuses/{sha}", payload);
    }
}
