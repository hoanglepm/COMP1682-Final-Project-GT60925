using System.Net.Http.Json;
using System.Text.Json;

namespace SecurePR.Infrastructure.GitHub;

public class GitHubApiClient
{
    private readonly HttpClient _http;

    public GitHubApiClient(string token, string apiBaseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/") };
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
        _http.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
        _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        _http.DefaultRequestHeaders.Add("User-Agent", "SecurePR-AI/1.0");
    }

    public async Task<JsonElement> GetAsync(string path, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync(path.TrimStart('/'), ct);
        resp.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct)).RootElement;
    }

    public async Task<JsonElement> PostAsync(string path, object body, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync(path.TrimStart('/'), body, ct);
        resp.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct)).RootElement;
    }

    public async Task<JsonElement> PatchAsync(string path, object body, CancellationToken ct = default)
    {
        var req = new HttpRequestMessage(HttpMethod.Patch, path.TrimStart('/'))
            { Content = JsonContent.Create(body) };
        var resp = await _http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct)).RootElement;
    }

    public async Task DeleteAsync(string path, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync(path.TrimStart('/'), ct);
        resp.EnsureSuccessStatusCode();
    }
}
