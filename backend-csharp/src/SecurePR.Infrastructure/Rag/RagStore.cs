using Microsoft.Data.Sqlite;
using System.Text.Json;
using SecurePR.Core;

namespace SecurePR.Infrastructure.Rag;

public record RagHit(string Source, string Text, int ChunkIndex, int TotalChunks, double Score);

public class RagStore(AppSettings settings)
{
    private SqliteConnection? _conn;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private async Task<SqliteConnection> GetConnAsync()
    {
        if (_conn != null) return _conn;
        await _lock.WaitAsync();
        try
        {
            if (_conn != null) return _conn;
            _conn = new SqliteConnection($"Data Source={settings.RagDbPath}");
            await _conn.OpenAsync();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS doc_chunks(
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                source TEXT NOT NULL, chunk_text TEXT NOT NULL,
                embedding TEXT NOT NULL, chunk_index INTEGER DEFAULT 0,
                total_chunks INTEGER DEFAULT 1,
                created_at TEXT DEFAULT (datetime('now')))";
            await cmd.ExecuteNonQueryAsync();
            return _conn;
        }
        finally { _lock.Release(); }
    }

    public async Task AddChunksAsync(string source, string[] chunks, double[][] embeddings,
        (int Index, int TotalChunks)[]? meta = null)
    {
        var conn = await GetConnAsync();
        for (int i = 0; i < chunks.Length; i++)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO doc_chunks(source,chunk_text,embedding,chunk_index,total_chunks)
                VALUES($src,$text,$emb,$idx,$total)";
            cmd.Parameters.AddWithValue("$src", source);
            cmd.Parameters.AddWithValue("$text", chunks[i]);
            cmd.Parameters.AddWithValue("$emb", JsonSerializer.Serialize(embeddings[i]));
            cmd.Parameters.AddWithValue("$idx", meta?[i].Index ?? i);
            cmd.Parameters.AddWithValue("$total", meta?[i].TotalChunks ?? chunks.Length);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public async Task<List<RagHit>> SearchAsync(double[] queryEmb, int topK)
    {
        var conn = await GetConnAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT source,chunk_text,embedding,chunk_index,total_chunks FROM doc_chunks";
        var scored = new List<RagHit>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var emb = JsonSerializer.Deserialize<double[]>(reader.GetString(2)) ?? [];
            scored.Add(new RagHit(reader.GetString(0), reader.GetString(1),
                reader.GetInt32(3), reader.GetInt32(4), CosineSimilarity(queryEmb, emb)));
        }
        return scored.OrderByDescending(h => h.Score).Take(Math.Max(topK, 1)).ToList();
    }

    public async Task<List<(string Source, int ChunkCount, string CreatedAt)>> ListSourcesAsync()
    {
        var conn = await GetConnAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT source,COUNT(*) as cnt,MIN(created_at) as created FROM doc_chunks GROUP BY source ORDER BY created DESC";
        var results = new List<(string, int, string)>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            results.Add((reader.GetString(0), reader.GetInt32(1), reader.GetString(2)));
        return results;
    }

    public async Task<int> DeleteBySourceAsync(string source)
    {
        var conn = await GetConnAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM doc_chunks WHERE source=$src";
        cmd.Parameters.AddWithValue("$src", source);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(int TotalChunks, int TotalSources, long DbSizeBytes)> GetStatsAsync()
    {
        var conn = await GetConnAsync();
        using var c1 = conn.CreateCommand();
        c1.CommandText = "SELECT COUNT(*) FROM doc_chunks";
        var totalChunks = Convert.ToInt32(await c1.ExecuteScalarAsync());
        using var c2 = conn.CreateCommand();
        c2.CommandText = "SELECT COUNT(DISTINCT source) FROM doc_chunks";
        var totalSources = Convert.ToInt32(await c2.ExecuteScalarAsync());
        long dbSize = 0;
        try { dbSize = new FileInfo(settings.RagDbPath).Length; } catch { }
        return (totalChunks, totalSources, dbSize);
    }

    private static double CosineSimilarity(double[] a, double[] b)
    {
        double dot = 0, na = 0, nb = 0;
        int len = Math.Min(a.Length, b.Length);
        for (int i = 0; i < len; i++) { dot += a[i]*b[i]; na += a[i]*a[i]; nb += b[i]*b[i]; }
        return (na <= 0 || nb <= 0) ? 0.0 : dot / Math.Sqrt(na * nb);
    }
}
