using SecurePR.Core;
using SecurePR.Core.Models;
using SecurePR.Infrastructure.AI;
using SecurePR.Infrastructure.Rag;

namespace SecurePR.Application.Services;

public record RagChunk(string RefId, string Source, string Text, int ChunkIndex, int TotalChunks, double Score);

public record RagContext(List<RagChunk> Chunks, string PromptText, string Status);

public class RagService(AppSettings settings, OpenAiClient openAi, RagStore ragStore)
{
    private static bool _warnedLocalEmbeddings;

    public async Task<RagContext> RetrieveAsync(IEnumerable<string> queries)
    {
        if (!settings.RagEnabled) return Empty("disabled");

        if (!openAi.IsEmbeddingConfigured() && !settings.RagAllowLocalEmbeddings)
        {
            if (!_warnedLocalEmbeddings)
            {
                _warnedLocalEmbeddings = true;
                Console.WriteLine("[RAG] Retrieval skipped: embedding not configured and local embeddings disabled.");
            }
            return Empty("no_embedding_model");
        }

        var filteredQueries = queries.Where(q => !string.IsNullOrWhiteSpace(q)).ToList();
        if (filteredQueries.Count == 0) return Empty("no_relevant_docs");

        try
        {
            var embeddings = await openAi.EmbedTextsAsync([.. filteredQueries]);
            var hitLists = await Task.WhenAll(embeddings.Select(e => ragStore.SearchAsync(e, settings.RagTopK)));
            var merged = MergeHits(hitLists, settings.RagTopK);

            if (merged.Count == 0) return Empty("no_documents");

            var relevant = merged.Where(h => h.Score >= settings.RagMinScore).ToList();
            if (relevant.Count == 0) return Empty("no_relevant_docs");

            var chunks = relevant.Select((h, i) => new RagChunk(
                $"R{i + 1}", h.Source, h.Text, h.ChunkIndex, h.TotalChunks, h.Score)).ToList();

            var promptText = string.Join("\n\n---\n\n", chunks.Select(c =>
                $"[{c.RefId} | source={c.Source} | chunk {c.ChunkIndex + 1}/{c.TotalChunks} | relevance {c.Score:F3}]\n{c.Text}"));

            return new RagContext(chunks, promptText, "ok");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[RAG] Retrieval failed: {ex.Message}");
            return Empty("error");
        }
    }

    private static List<RagHit> MergeHits(IEnumerable<IEnumerable<RagHit>> hitLists, int topK)
    {
        var best = new Dictionary<string, RagHit>();
        foreach (var hits in hitLists)
            foreach (var hit in hits)
            {
                var key = $"{hit.Source}#{hit.ChunkIndex}";
                if (!best.TryGetValue(key, out var existing) || hit.Score > existing.Score)
                    best[key] = hit;
            }
        return [.. best.Values.OrderByDescending(h => h.Score).Take(Math.Max(topK, 1))];
    }

    private static RagContext Empty(string status) => new([], "", status);

    public static PolicySource ToPolicySource(RagChunk chunk)
    {
        var collapsed = System.Text.RegularExpressions.Regex.Replace(chunk.Text, @"\s+", " ").Trim();
        const int maxChars = 200;
        var excerpt = collapsed.Length > maxChars ? collapsed[..maxChars].TrimEnd() + "…" : collapsed;
        return new PolicySource
        {
            Source = chunk.Source, ChunkIndex = chunk.ChunkIndex,
            TotalChunks = chunk.TotalChunks, Score = chunk.Score, Excerpt = excerpt
        };
    }

    public static string? SummarizeStatuses(List<string> statuses)
    {
        if (statuses.Count == 0) return null;
        return statuses.Contains("ok") ? "ok" : statuses[0];
    }

    public static List<string> BuildRagQueries(string filePath, string patch)
    {
        var addedLines = patch.Split('\n')
            .Where(l => l.StartsWith('+') && !l.StartsWith("+++"))
            .Select(l => l[1..].Trim())
            .Where(l => l.Length > 0)
            .ToList();

        if (addedLines.Count == 0) return [];

        var combined = string.Join("\n", addedLines);
        var maxChars = 4000;
        if (combined.Length > maxChars) combined = combined[..maxChars];
        return [$"File: {filePath}\n{combined}"];
    }
}
