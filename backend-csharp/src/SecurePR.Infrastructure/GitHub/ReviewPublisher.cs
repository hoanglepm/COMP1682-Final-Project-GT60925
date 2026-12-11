namespace SecurePR.Infrastructure.GitHub;

public class ReviewPublisher(string token, string apiBaseUrl)
{
    private readonly GitHubApiClient _client = new(token, apiBaseUrl);

    public async Task CreateReviewAsync(string owner, string repo, int prNumber,
        string commitId, string body, IEnumerable<object> comments)
    {
        var payload = new { commit_id = commitId, body, @event = "COMMENT", comments };
        await _client.PostAsync($"/repos/{owner}/{repo}/pulls/{prNumber}/reviews", payload);
    }

    public async Task CreateReviewCommentAsync(string owner, string repo, int prNumber,
        string commitId, string path, int line, string body, string side = "RIGHT")
    {
        var payload = new { body, commit_id = commitId, path, line, side };
        await _client.PostAsync($"/repos/{owner}/{repo}/pulls/{prNumber}/comments", payload);
    }

    public async Task PostIssueCommentAsync(string owner, string repo, int prNumber, string body)
    {
        await _client.PostAsync($"/repos/{owner}/{repo}/issues/{prNumber}/comments", new { body });
    }
}
