using System.Text.Json;
using SecurePR.Core;
using SecurePR.Core.Models;

namespace SecurePR.Infrastructure.Persistence;

public class RepoStore(AppSettings settings)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private List<ConnectedRepo>? _cache;

    private string DbPath => settings.ReposDbPath;

    private async Task<List<ConnectedRepo>> LoadAsync()
    {
        if (_cache != null) return _cache;
        if (!File.Exists(DbPath)) return _cache = [];
        var json = await File.ReadAllTextAsync(DbPath);
        _cache = JsonSerializer.Deserialize<List<ConnectedRepo>>(json) ?? [];
        return _cache;
    }

    private async Task SaveAsync(List<ConnectedRepo> repos)
    {
        var dir = Path.GetDirectoryName(DbPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(DbPath, JsonSerializer.Serialize(repos, new JsonSerializerOptions { WriteIndented = true }));
        _cache = repos;
    }

    public async Task<ConnectedRepo> InsertAsync(string owner, string name, string url, string host, string encryptedToken)
    {
        await _lock.WaitAsync();
        try
        {
            var repos = await LoadAsync();
            if (repos.Any(r => r.Host == host && r.Owner == owner && r.Name == name))
                throw new InvalidOperationException("UNIQUE constraint failed: duplicate repo");

            var repo = new ConnectedRepo
            {
                Id = Guid.NewGuid().ToString(),
                Owner = owner, Name = name, Url = url, Host = host,
                EncryptedToken = encryptedToken, Status = "active",
                LastSync = DateTime.UtcNow.ToString("O")
            };
            repos.Add(repo);
            await SaveAsync(repos);
            return repo;
        }
        finally { _lock.Release(); }
    }

    public async Task<ConnectedRepo?> GetByIdAsync(string id)
    {
        await _lock.WaitAsync();
        try { return (await LoadAsync()).FirstOrDefault(r => r.Id == id); }
        finally { _lock.Release(); }
    }

    public async Task<ConnectedRepo?> GetByOwnerNameAsync(string owner, string name, string? host = null)
    {
        await _lock.WaitAsync();
        try
        {
            var repos = await LoadAsync();
            return host != null
                ? repos.FirstOrDefault(r => r.Host == host && r.Owner == owner && r.Name == name)
                : repos.FirstOrDefault(r => r.Owner == owner && r.Name == name);
        }
        finally { _lock.Release(); }
    }

    public async Task<List<ConnectedRepo>> ListAsync()
    {
        await _lock.WaitAsync();
        try { return (await LoadAsync()).OrderByDescending(r => r.LastSync).ToList(); }
        finally { _lock.Release(); }
    }

    public async Task<ConnectedRepo?> SetWebhookAsync(string id, int webhookId)
    {
        await _lock.WaitAsync();
        try
        {
            var repos = await LoadAsync();
            var idx = repos.FindIndex(r => r.Id == id);
            if (idx < 0) return null;
            repos[idx].WebhookId = webhookId;
            await SaveAsync(repos);
            return repos[idx];
        }
        finally { _lock.Release(); }
    }

    public async Task<bool> DeleteAsync(string id)
    {
        await _lock.WaitAsync();
        try
        {
            var repos = await LoadAsync();
            var removed = repos.RemoveAll(r => r.Id == id);
            if (removed > 0) await SaveAsync(repos);
            return removed > 0;
        }
        finally { _lock.Release(); }
    }
}
