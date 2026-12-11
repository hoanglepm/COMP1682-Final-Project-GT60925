using SecurePR.Core;
using SecurePR.Core.Models;
using SecurePR.Infrastructure.GitHub;
using SecurePR.Infrastructure.Persistence;
using SecurePR.Infrastructure.Security;

namespace SecurePR.Application.Services;

public class RepoService(
    AppSettings settings,
    RepoStore repoStore,
    JobStore jobStore,
    HostService hostService,
    IngestService ingestService)
{
    private string? WebhookTargetUrl() =>
        settings.PublicBaseUrl != null
            ? $"{settings.PublicBaseUrl.TrimEnd('/')}/ingest/github-actions"
            : null;

    public async Task<(ConnectedRepoSafe Repo, int QueuedScans)> ConnectRepoAsync(string repoUrl, string githubToken)
    {
        if (string.IsNullOrEmpty(githubToken))
            throw new ValidationException("githubToken is required");

        var (host, owner, name) = hostService.ParseRepoUrl(repoUrl);
        var apiBaseUrl = hostService.ApiBaseUrlForHost(host);
        var client = new RepoWebhookClient(githubToken, apiBaseUrl);

        try { await client.GetRepoAsync(owner, name); }
        catch (HttpRequestException ex) when ((int?)ex.StatusCode is 401 or 403)
        { throw new VcsIntegrationException($"Token is invalid or lacks repo access on {host}"); }
        catch (HttpRequestException ex) when ((int?)ex.StatusCode is 404)
        { throw new VcsIntegrationException("Repository not found (check the URL and token permissions)"); }
        catch (Exception ex)
        { throw new VcsIntegrationException($"Failed to reach {host}: {ex.Message}"); }

        var encryptedToken = HmacService.EncryptSecret(githubToken, settings.TokenEncryptionKey);
        ConnectedRepoSafe repo;
        try { repo = await repoStore.InsertRepoAsync(owner, name, repoUrl, host, encryptedToken); }
        catch (Exception ex) when (ex.Message.Contains("DUPLICATE_REPO"))
        { throw new ValidationException("Repository already connected"); }

        var targetUrl = WebhookTargetUrl();
        if (targetUrl != null)
        {
            try
            {
                var webhookId = await EnsureWebhookAsync(client, owner, name, targetUrl);
                repo = await repoStore.SetWebhookAsync(repo.Id, webhookId) ?? repo;
            }
            catch (Exception ex)
            { Console.Error.WriteLine($"Auto-webhook failed for {owner}/{name}: {ex.Message}"); }
        }

        var queued = await ScanOpenPrsAsync(client, owner, name, githubToken, host, apiBaseUrl);
        return (repo, queued);
    }

    public Task<List<ConnectedRepoSafe>> ListReposAsync() => repoStore.ListReposAsync();

    public async Task<ConnectedRepoSafe> ConfigureWebhookAsync(string id)
    {
        var row = await repoStore.GetByIdAsync(id)
            ?? throw new ValidationException("Repository not found");
        var targetUrl = WebhookTargetUrl()
            ?? throw new ConfigurationException("PUBLIC_BASE_URL is not configured; cannot register a webhook");

        var token = HmacService.DecryptSecret(row.EncryptedToken, settings.TokenEncryptionKey);
        var client = new RepoWebhookClient(token, hostService.ApiBaseUrlForHost(row.Host));
        int webhookId;
        try { webhookId = await EnsureWebhookAsync(client, row.Owner, row.Name, targetUrl); }
        catch (HttpRequestException ex) when ((int?)ex.StatusCode is 401 or 403)
        { throw new VcsIntegrationException("Token lacks webhook permission."); }
        catch (Exception ex)
        { throw new VcsIntegrationException($"Failed to create webhook: {ex.Message}"); }

        return await repoStore.SetWebhookAsync(id, webhookId)
            ?? throw new ValidationException("Repository not found");
    }

    public async Task<(bool Found, int DeletedScans)> DisconnectRepoAsync(string id)
    {
        var row = await repoStore.GetByIdAsync(id);
        if (row == null) return (false, 0);

        if (row.WebhookId.HasValue)
        {
            try
            {
                var token = HmacService.DecryptSecret(row.EncryptedToken, settings.TokenEncryptionKey);
                var client = new RepoWebhookClient(token, hostService.ApiBaseUrlForHost(row.Host));
                await client.DeleteWebhookAsync(row.Owner, row.Name, row.WebhookId.Value);
            }
            catch (Exception ex) { Console.Error.WriteLine($"Failed to delete webhook: {ex.Message}"); }
        }

        await repoStore.DeleteAsync(id);
        var deleted = await jobStore.DeleteByRepoAsync(row.Owner, row.Name, row.Host);
        return (true, deleted);
    }

    private async Task<int> EnsureWebhookAsync(RepoWebhookClient client, string owner, string name, string targetUrl)
    {
        try { return await client.CreateWebhookAsync(owner, name, targetUrl, settings.SecurePrIngestSecret); }
        catch (HttpRequestException ex) when ((int?)ex.StatusCode is 422)
        {
            var hooks = await client.ListWebhooksAsync(owner, name);
            var existing = hooks.FirstOrDefault(h => h.Url == targetUrl);
            if (existing == default) throw;
            await client.UpdateWebhookAsync(owner, name, existing.Id, targetUrl, settings.SecurePrIngestSecret);
            return existing.Id;
        }
    }

    private async Task<int> ScanOpenPrsAsync(RepoWebhookClient client, string owner, string name,
        string token, string host, string apiBaseUrl)
    {
        if (!settings.ScanOpenPrsOnConnect || settings.MaxOpenPrsToScan <= 0) return 0;
        List<(int Number, string? HeadSha)> prs;
        try { prs = await client.ListOpenPullRequestsAsync(owner, name, settings.MaxOpenPrsToScan); }
        catch (Exception ex) { Console.Error.WriteLine($"Could not list PRs: {ex.Message}"); return 0; }

        var mode = settings.StatusReportingMode.ToLowerInvariant();
        var queued = 0;
        foreach (var (num, sha) in prs)
        {
            if (string.IsNullOrEmpty(sha)) continue;
            try
            {
                var checkRunId = await ingestService.CreateCheckRunIfEnabledAsync(token, owner, name, sha, mode, apiBaseUrl);
                var job = await ingestService.CreateJobAsync(owner, name, num, sha, token,
                    default, checkRunId, mode, host, apiBaseUrl);
                await ingestService.EnqueueJobAsync(job);
                queued++;
            }
            catch (Exception ex) { Console.Error.WriteLine($"Failed to queue {owner}/{name}#{num}: {ex.Message}"); }
        }
        return queued;
    }
}
