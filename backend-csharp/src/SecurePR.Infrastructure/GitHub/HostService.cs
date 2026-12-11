using System.Text.RegularExpressions;
using System.Text.Json;
using SecurePR.Core;

namespace SecurePR.Infrastructure.GitHub;

public class HostService(AppSettings settings)
{
    public const string GitHubDotComHost = "github.com";
    public const string GitHubDotComApi = "https://api.github.com";

    public string ApiBaseUrlForHost(string host)
    {
        var normalized = NormalizeHost(host);
        return normalized == GitHubDotComHost
            ? GitHubDotComApi
            : $"https://{normalized}/api/v3";
    }

    public static string NormalizeHost(string host) =>
        (host ?? "").Trim().ToLowerInvariant().TrimEnd('/');

    public bool IsAllowedHost(string host) =>
        settings.GitHubAllowedHosts.Contains(NormalizeHost(host));

    public string AssertAllowedHost(string host)
    {
        var normalized = NormalizeHost(host);
        if (!IsAllowedHost(normalized))
            throw new ValidationException(
                $"GitHub host '{normalized}' is not allowed. Allowed: {string.Join(", ", settings.GitHubAllowedHosts)}");
        return normalized;
    }

    private static readonly Regex RepoPathRe =
        new(@"^/?([^/]+)/([^/]+?)(?:\.git)?/?$", RegexOptions.Compiled);
    private static readonly Regex ScpRe =
        new(@"^(?:ssh://)?(?:[^@/]+@)?([^/:]+):(.+)$", RegexOptions.Compiled);

    public (string Host, string Owner, string Name) ParseRepoUrl(string url)
    {
        var raw = (url ?? "").Trim();
        if (string.IsNullOrEmpty(raw))
            throw new ValidationException("repoUrl is required");

        string host, pathname;
        var scpMatch = ScpRe.Match(raw);
        if (scpMatch.Success && !raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                             && !raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            host = scpMatch.Groups[1].Value;
            pathname = scpMatch.Groups[2].Value;
        }
        else
        {
            if (!raw.Contains("://")) raw = "https://" + raw;
            var uri = new Uri(raw);
            host = uri.Host;
            pathname = uri.AbsolutePath;
        }

        var pathMatch = RepoPathRe.Match(pathname);
        if (!pathMatch.Success)
            throw new ValidationException("repoUrl must look like https://github.com/owner/repo");

        return (AssertAllowedHost(host), pathMatch.Groups[1].Value, pathMatch.Groups[2].Value);
    }

    public string? HostFromWebhookPayload(JsonElement payload)
    {
        if (!payload.TryGetProperty("repository", out var repoEl) ||
            repoEl.ValueKind != JsonValueKind.Object) return null;

        foreach (var key in new[] { "html_url", "url", "clone_url" })
        {
            if (repoEl.TryGetProperty(key, out var urlEl) &&
                urlEl.ValueKind == JsonValueKind.String)
            {
                var urlStr = urlEl.GetString();
                if (!string.IsNullOrEmpty(urlStr) &&
                    Uri.TryCreate(urlStr, UriKind.Absolute, out var uri))
                {
                    var h = uri.Host.ToLowerInvariant();
                    return h == "api.github.com" ? GitHubDotComHost : h;
                }
            }
        }
        return null;
    }
}
