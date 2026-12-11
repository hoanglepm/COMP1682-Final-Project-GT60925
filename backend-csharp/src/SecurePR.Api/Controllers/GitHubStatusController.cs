using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecurePR.Infrastructure.GitHub;

namespace SecurePR.Api.Controllers;

[ApiController]
[Authorize]
public class GitHubStatusController : ControllerBase
{
    [HttpGet("/github/status/{owner}/{repo}/{sha}")]
    public async Task<IActionResult> GetStatus(string owner, string repo, string sha,
        [FromHeader(Name = "X-SecurePR-GitHub-Token")] string? token,
        [FromQuery(Name = "api_base_url")] string apiBaseUrl = "https://api.github.com")
    {
        if (string.IsNullOrEmpty(token))
            return BadRequest(new { detail = "X-SecurePR-GitHub-Token header is required" });

        var client = new GitHubApiClient(token, apiBaseUrl);
        try
        {
            var checkRuns = await client.GetAsync($"/repos/{owner}/{repo}/commits/{sha}/check-runs");
            var statuses = await client.GetAsync($"/repos/{owner}/{repo}/commits/{sha}/statuses");
            return Ok(new { owner, repo, sha, check_runs = checkRuns, statuses });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode((int)(ex.StatusCode ?? System.Net.HttpStatusCode.InternalServerError),
                new { detail = ex.Message });
        }
    }
}
