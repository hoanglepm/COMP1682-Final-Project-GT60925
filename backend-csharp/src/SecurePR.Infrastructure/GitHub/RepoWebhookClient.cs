using System.Text.Json;

namespace SecurePR.Infrastructure.GitHub;

public class RepoWebhookClient(string token, string apiBaseUrl)
{
    private readonly GitHubApiClient _client = new(token, apiBaseUrl);

    public async Task<JsonElement> GetRepoAsync(string owner, string repo) =>
        await _client.GetAsync($"/repos/{owner}/{repo}");

    public async Task<List<(int Number, string? HeadSha)>> ListOpenPullRequestsAsync(
        string owner, string repo, int limit)
    {
        var prs = new List<(int, string?)>();
        for (int page = 1; prs.Count < limit; page++)
        {
            var perPage = Math.Min(100, limit - prs.Count);
            var r = await _client.GetAsync(
                $"/repos/{owner}/{repo}/pulls?state=open&sort=created&direction=desc&per_page={perPage}&page={page}");
            var batch = r.EnumerateArray().ToList();
            foreach (var pr in batch.Take(perPage))
            {
                var num = pr.GetProperty("number").GetInt32();
                var sha = pr.TryGetProperty("head", out var h) && h.TryGetProperty("sha", out var s)
                    ? s.GetString() : null;
                prs.Add((num, sha));
            }
            if (batch.Count < perPage) break;
        }
        return prs;
    }

    public async Task<int> CreateWebhookAsync(string owner, string repo, string targetUrl, string secret)
    {
        var payload = new
        {
            name = "web", active = true, events = new[] { "pull_request" },
            config = new { url = targetUrl, content_type = "json", secret, insecure_ssl = "0" }
        };
        var r = await _client.PostAsync($"/repos/{owner}/{repo}/hooks", payload);
        return r.GetProperty("id").GetInt32();
    }

    public async Task<List<(int Id, string? Url)>> ListWebhooksAsync(string owner, string repo)
    {
        var r = await _client.GetAsync($"/repos/{owner}/{repo}/hooks");
        return r.EnumerateArray()
            .Select(h => (h.GetProperty("id").GetInt32(),
                h.TryGetProperty("config", out var c) && c.TryGetProperty("url", out var u)
                    ? u.GetString() : null))
            .ToList();
    }

    public async Task UpdateWebhookAsync(string owner, string repo, int hookId, string targetUrl, string secret)
    {
        var payload = new
        {
            active = true, events = new[] { "pull_request" },
            config = new { url = targetUrl, content_type = "json", secret, insecure_ssl = "0" }
        };
        await _client.PatchAsync($"/repos/{owner}/{repo}/hooks/{hookId}", payload);
    }

    public async Task DeleteWebhookAsync(string owner, string repo, int hookId) =>
        await _client.DeleteAsync($"/repos/{owner}/{repo}/hooks/{hookId}");
}
