using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecurePR.Application.Services;
using SecurePR.Core;
using SecurePR.Infrastructure.AI;
using SecurePR.Infrastructure.Rag;

namespace SecurePR.Api.Controllers;

[ApiController]
[Authorize]
public class RagController(AppSettings settings, RagService ragService, OpenAiClient openAi, RagStore ragStore) : ControllerBase
{
    private IActionResult RequireRag()
    {
        if (!settings.RagEnabled)
            return BadRequest(new { detail = "RAG is disabled (RAG_ENABLED=false)" });
        return null!;
    }

    [HttpPost("/rag/ingest/text")]
    public async Task<IActionResult> IngestText([FromBody] IngestTextRequest req)
    {
        var guard = RequireRag(); if (guard != null) return guard;
        if (req.Documents == null || req.Documents.Length == 0)
            return BadRequest(new { detail = "documents must be a non-empty array of strings" });

        var sources = req.Sources ?? req.Documents.Select((_, i) => $"text-{i}").ToArray();
        if (sources.Length != req.Documents.Length)
            return BadRequest(new { detail = "sources length must match documents length" });

        var totalChunks = 0;
        for (int i = 0; i < req.Documents.Length; i++)
        {
            var chunks = TextChunker.ChunkText(req.Documents[i], settings.RagChunkSizeChars, settings.RagChunkOverlapChars);
            if (chunks.Count == 0) continue;
            var texts = chunks.Select(c => c.Text).ToArray();
            var embs = await openAi.EmbedTextsAsync(texts);
            var meta = chunks.Select(c => (c.Index, c.TotalChunks)).ToArray();
            await ragStore.AddChunksAsync(sources[i], texts, embs, meta);
            totalChunks += chunks.Count;
        }
        return Ok(new { ok = true, ingested_chunks = totalChunks });
    }

    [HttpPost("/rag/search")]
    public async Task<IActionResult> Search([FromBody] SearchRequest req)
    {
        var guard = RequireRag(); if (guard != null) return guard;
        if (string.IsNullOrEmpty(req.Query)) return BadRequest(new { detail = "query is required" });

        var topK = req.TopK ?? settings.RagTopK;
        var embs = await openAi.EmbedTextsAsync([req.Query]);
        var hits = await ragStore.SearchAsync(embs[0], topK);
        return Ok(new
        {
            ok = true, query = req.Query, top_k = topK, min_score = settings.RagMinScore,
            hits = hits.Select(h => new
            {
                source = h.Source, score = h.Score, text = h.Text,
                chunk_index = h.ChunkIndex, total_chunks = h.TotalChunks,
                above_min_score = h.Score >= settings.RagMinScore
            })
        });
    }

    [HttpPost("/rag/ask")]
    public async Task<IActionResult> Ask([FromBody] AskRequest req)
    {
        var guard = RequireRag(); if (guard != null) return guard;
        if (string.IsNullOrEmpty(req.Question)) return BadRequest(new { detail = "question is required" });

        var topK = req.TopK ?? settings.RagTopK;
        var ragCtx = await ragService.RetrieveAsync([req.Question]);
        string answer;
        bool llmUsed;
        if (ragCtx.Status == "ok" && !string.IsNullOrEmpty(settings.OpenAiApiKey))
        {
            var prompt = $"Use the following context to answer the question.\n\nContext:\n{ragCtx.PromptText}\n\nQuestion: {req.Question}";
            answer = await openAi.ChatCompletionAsync("You are a helpful assistant.", prompt);
            llmUsed = true;
        }
        else
        {
            answer = "RAG context unavailable or LLM not configured.";
            llmUsed = false;
        }
        return Ok(new { ok = true, question = req.Question, answer, sources = ragCtx.Chunks.Select(c => c.Source).Distinct(), llm_used = llmUsed });
    }

    [HttpGet("/rag/sources")]
    public async Task<IActionResult> Sources()
    {
        var guard = RequireRag(); if (guard != null) return guard;
        var sources = await ragStore.ListSourcesAsync();
        return Ok(new { ok = true, sources = sources.Select(s => new { source = s.Source, chunk_count = s.ChunkCount, created_at = s.CreatedAt }) });
    }

    [HttpDelete("/rag/sources/{source}")]
    public async Task<IActionResult> DeleteSource(string source)
    {
        var guard = RequireRag(); if (guard != null) return guard;
        var decoded = Uri.UnescapeDataString(source);
        var deleted = await ragStore.DeleteBySourceAsync(decoded);
        return Ok(new { ok = true, source = decoded, deleted_chunks = deleted });
    }

    [HttpGet("/rag/stats")]
    public async Task<IActionResult> Stats()
    {
        var guard = RequireRag(); if (guard != null) return guard;
        var (totalChunks, totalSources, dbSize) = await ragStore.GetStatsAsync();
        var embeddingType = openAi.IsEmbeddingConfigured() ? "openai"
            : settings.RagAllowLocalEmbeddings ? "local-hash" : "unavailable";
        return Ok(new
        {
            ok = true, total_chunks = totalChunks, total_sources = totalSources,
            db_size_bytes = dbSize, embedding = embeddingType,
            top_k = settings.RagTopK, min_score = settings.RagMinScore
        });
    }
}

public record IngestTextRequest(string[]? Documents, string[]? Sources);
public record SearchRequest(string? Query, [property: System.Text.Json.Serialization.JsonPropertyName("top_k")] int? TopK);
public record AskRequest(string? Question, [property: System.Text.Json.Serialization.JsonPropertyName("top_k")] int? TopK);
