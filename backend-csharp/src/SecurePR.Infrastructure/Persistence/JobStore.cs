using System.Text.Json;
using SecurePR.Core;

namespace SecurePR.Infrastructure.Persistence;

public record JobRecord(
    string Id, string Status, string CreatedAt, string UpdatedAt,
    string Owner, string Repo, string Host, int PrNumber, string HeadSha,
    string PrState, Dictionary<string, object?>? Result, string? Error);

public class JobStore(AppSettings settings)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private List<JobRecord>? _cache;

    private string DbPath => settings.JobsDbPath;

    private async Task<List<JobRecord>> LoadAsync()
    {
        if (_cache != null) return _cache;
        if (!File.Exists(DbPath)) return _cache = [];
        var json = await File.ReadAllTextAsync(DbPath);
        _cache = JsonSerializer.Deserialize<List<JobRecord>>(json) ?? [];
        return _cache;
    }

    private async Task SaveAsync(List<JobRecord> jobs)
    {
        var dir = Path.GetDirectoryName(DbPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(DbPath, JsonSerializer.Serialize(jobs, new JsonSerializerOptions { WriteIndented = true }));
        _cache = jobs;
    }

    private static string Now() => DateTime.UtcNow.ToString("O");

    public async Task<JobRecord> CreateAsync(string jobId, string owner, string repo, int prNumber, string headSha, string host = "github.com")
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var now = Now();
            var record = new JobRecord(jobId, "queued", now, now, owner, repo, host, prNumber, headSha, "open", null, null);
            jobs.Add(record);
            await SaveAsync(jobs);
            return record;
        }
        finally { _lock.Release(); }
    }

    public async Task SetStatusAsync(string jobId, string status)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var idx = jobs.FindIndex(j => j.Id == jobId);
            if (idx >= 0) jobs[idx] = jobs[idx] with { Status = status, UpdatedAt = Now() };
            await SaveAsync(jobs);
        }
        finally { _lock.Release(); }
    }

    public async Task SetResultAsync(string jobId, Dictionary<string, object?> result)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var idx = jobs.FindIndex(j => j.Id == jobId);
            if (idx >= 0) jobs[idx] = jobs[idx] with { Status = "done", Result = result, UpdatedAt = Now() };
            await SaveAsync(jobs);
        }
        finally { _lock.Release(); }
    }

    public async Task SetErrorAsync(string jobId, string error)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var idx = jobs.FindIndex(j => j.Id == jobId);
            if (idx >= 0) jobs[idx] = jobs[idx] with { Status = "failed", Error = error, UpdatedAt = Now() };
            await SaveAsync(jobs);
        }
        finally { _lock.Release(); }
    }

    public async Task<int> MarkPrClosedAsync(string owner, string repo, int prNumber, string host = "github.com")
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var count = 0;
            for (var i = 0; i < jobs.Count; i++)
            {
                var j = jobs[i];
                if (j.Owner == owner && j.Repo == repo && j.PrNumber == prNumber && j.Host == host)
                {
                    jobs[i] = j with { PrState = "closed", UpdatedAt = Now() };
                    count++;
                }
            }
            if (count > 0) await SaveAsync(jobs);
            return count;
        }
        finally { _lock.Release(); }
    }

    public async Task<List<JobRecord>> ListAsync(bool includeClosed = false)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            return jobs
                .Where(j => includeClosed || j.PrState == "open")
                .OrderByDescending(j => j.CreatedAt)
                .ToList();
        }
        finally { _lock.Release(); }
    }

    public async Task<JobRecord?> GetAsync(string jobId)
    {
        await _lock.WaitAsync();
        try { return (await LoadAsync()).FirstOrDefault(j => j.Id == jobId); }
        finally { _lock.Release(); }
    }

    public async Task<bool> DeleteAsync(string jobId)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var removed = jobs.RemoveAll(j => j.Id == jobId);
            if (removed > 0) await SaveAsync(jobs);
            return removed > 0;
        }
        finally { _lock.Release(); }
    }

    public async Task<int> DeleteAllAsync(string? status = null, string? prState = null)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var removed = jobs.RemoveAll(j =>
                (status == null || j.Status == status) &&
                (prState == null || j.PrState == prState));
            if (removed > 0) await SaveAsync(jobs);
            return removed;
        }
        finally { _lock.Release(); }
    }

    public async Task<int> DeleteByRepoAsync(string owner, string repo, string host)
    {
        await _lock.WaitAsync();
        try
        {
            var jobs = await LoadAsync();
            var removed = jobs.RemoveAll(j => j.Owner == owner && j.Repo == repo && j.Host == host);
            if (removed > 0) await SaveAsync(jobs);
            return removed;
        }
        finally { _lock.Release(); }
    }
}
