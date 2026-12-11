using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecurePR.Application.Services;
using SecurePR.Core;

namespace SecurePR.Api.Controllers;

[ApiController]
[Authorize]
public class ReposController(RepoService repoService) : ControllerBase
{
    [HttpPost("/repos")]
    public async Task<IActionResult> Connect([FromBody] ConnectRepoRequest req)
    {
        if (string.IsNullOrEmpty(req.RepoUrl))
            return BadRequest(new { detail = "repoUrl is required" });
        try
        {
            var (repo, queued) = await repoService.ConnectRepoAsync(req.RepoUrl, req.GitHubToken ?? "");
            return Ok(new
            {
                repo.Id, repo.Owner, repo.Name, repo.Url, repo.Host,
                repo.WebhookConfigured, repo.LastSync, repo.Status,
                queued_scans = queued
            });
        }
        catch (ValidationException ex) { return BadRequest(new { detail = ex.Message }); }
        catch (VcsIntegrationException ex) { return UnprocessableEntity(new { detail = ex.Message }); }
        catch (ConfigurationException ex) { return BadRequest(new { detail = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { detail = ex.Message }); }
    }

    [HttpGet("/repos")]
    public async Task<IActionResult> List()
    {
        var repos = await repoService.ListReposAsync();
        return Ok(repos);
    }

    [HttpPost("/repos/{id}/webhook")]
    public async Task<IActionResult> ConfigureWebhook(string id)
    {
        try { return Ok(await repoService.ConfigureWebhookAsync(id)); }
        catch (ValidationException ex) { return BadRequest(new { detail = ex.Message }); }
        catch (VcsIntegrationException ex) { return UnprocessableEntity(new { detail = ex.Message }); }
        catch (ConfigurationException ex) { return BadRequest(new { detail = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { detail = ex.Message }); }
    }

    [HttpDelete("/repos/{id}")]
    public async Task<IActionResult> Disconnect(string id)
    {
        try
        {
            var (found, deletedScans) = await repoService.DisconnectRepoAsync(id);
            if (!found) return NotFound(new { detail = "Repository not found" });
            return Ok(new { ok = true, deleted_scans = deletedScans });
        }
        catch (Exception ex) { return StatusCode(500, new { detail = ex.Message }); }
    }
}

public record ConnectRepoRequest(string? RepoUrl, string? GitHubToken);
