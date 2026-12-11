using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecurePR.Application.Services;
using SecurePR.Core;
using SecurePR.Infrastructure.GitHub;
using SecurePR.Infrastructure.Persistence;
using SecurePR.Infrastructure.Security;

namespace SecurePR.Api.Controllers;

[ApiController]
[AllowAnonymous]
public class IngestController(
    AppSettings settings,
    IngestService ingestService,
    HostService hostService,
    RepoStore repoStore,
    JobStore jobStore) : ControllerBase
{
    [HttpPost("/ingest/github-actions")]
    public async Task<IActionResult> Ingest()
    {
        var rawBody = HttpContext.Items["RawBody"] as byte[] ?? [];

        var sig = (Request.Headers["X-Hub-Signature-256"].FirstOrDefault()
                   ?? Request.Headers["X-SecurePR-Signature"].FirstOrDefault());
        if (!HmacService.VerifyHmacSha256(settings.SecurePrIngestSecret, rawBody, sig))
            return Unauthorized(new { detail = "Invalid signature" });

        if (Request.Headers["X-GitHub-Event"].FirstOrDefault() == "ping")
            return Ok(new { ok = true, pong = true });

        JsonElement payload;
        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            payload = doc.RootElement.Clone();
        }
        catch { return BadRequest(new { detail = "Invalid JSON" }); }

        string owner, repoName, headSha;
        int prNumber;
        try { (owner, repoName, prNumber, headSha) = IngestService.ValidateGithubPayload(payload); }
        catch (ValidationException ex) { return BadRequest(new { detail = ex.Message }); }

        var headerHost = Request.Headers["X-SecurePR-GitHub-Host"].FirstOrDefault()?.Trim();
        var payloadHost = headerHost ?? hostService.HostFromWebhookPayload(payload);
        if (payloadHost != null && !hostService.IsAllowedHost(payloadHost))
            return BadRequest(new { detail = $"GitHub host '{payloadHost}' is not allowed" });
        var host = (payloadHost ?? HostService.GitHubDotComHost).ToLowerInvariant();

        if (IngestService.IsPullRequestClosed(payload))
        {
            var hidden = await jobStore.MarkPrClosedAsync(owner, repoName, prNumber, host);
            return Ok(new { ok = true, queued = false, skipped = "pr_closed", hidden_scans = hidden });
        }

        var token = Request.Headers["X-SecurePR-GitHub-Token"].FirstOrDefault();
        if (string.IsNullOrEmpty(token))
        {
            var connectedRepo = await repoStore.GetByOwnerNameAsync(owner, repoName, host);
            if (connectedRepo != null)
                token = HmacService.DecryptSecret(connectedRepo.EncryptedToken, settings.TokenEncryptionKey);
        }
        if (string.IsNullOrEmpty(token))
            return BadRequest(new { detail = $"No GitHub token for {owner}/{repoName} on {host}. Connect the repository (POST /repos) or send X-SecurePR-Github-Token." });

        var apiBaseUrl = hostService.ApiBaseUrlForHost(host);
        var mode = settings.StatusReportingMode.ToLowerInvariant();
        var checkRunId = await ingestService.CreateCheckRunIfEnabledAsync(token, owner, repoName, headSha, mode, apiBaseUrl);
        var job = await ingestService.CreateJobAsync(owner, repoName, prNumber, headSha, token, payload, checkRunId, mode, host, apiBaseUrl);
        await ingestService.EnqueueJobAsync(job);

        return Ok(new { ok = true, queued = true, job_id = job.JobId, check_run_id = checkRunId, mode, host });
    }
}
