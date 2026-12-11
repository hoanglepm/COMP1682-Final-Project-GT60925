using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SecurePR.Core;

namespace SecurePR.Infrastructure.AI;

public class OpenAiClient(AppSettings settings)
{
    private readonly HttpClient _http = new();

    public bool IsEmbeddingConfigured() =>
        !string.IsNullOrEmpty(settings.OpenAiApiKey) &&
        !string.IsNullOrEmpty(settings.OpenAiEmbeddingModel);

    public async Task<string> ChatCompletionAsync(string systemPrompt, string userPrompt)
    {
        if (string.IsNullOrEmpty(settings.OpenAiApiKey))
            throw new LlmProviderException("OpenAI API key not configured");
        if (string.IsNullOrEmpty(settings.OpenAiModel))
            throw new LlmProviderException("OPENAI_MODEL not set");

        var url = $"{(settings.OpenAiBaseUrl ?? "https://api.openai.com").TrimEnd('/')}/v1/chat/completions";
        var body = new
        {
            model = settings.OpenAiModel,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            },
            temperature = settings.LlmTemperature
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Add("Authorization", $"Bearer {settings.OpenAiApiKey}");
        req.Content = JsonContent.Create(body);
        var resp = await _http.SendAsync(req);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("choices")[0].GetProperty("message").GetProperty("content")
            .GetString()?.Trim() ?? "";
    }

    public async Task<string> ChatCompletionJsonAsync(string systemPrompt, string userPrompt)
    {
        var content = await ChatCompletionAsync(systemPrompt, userPrompt);
        if (content.StartsWith("```"))
            content = content.Replace("```json\n", "").Replace("```\n", "").Replace("```", "").Trim();
        return content;
    }

    public async Task<double[][]> EmbedTextsAsync(string[] texts)
    {
        if (!IsEmbeddingConfigured())
        {
            Console.WriteLine($"[RAG] Using local hash embeddings for {texts.Length} text(s)");
            return texts.Select(LocalEmbed).ToArray();
        }
        var url = $"{(settings.OpenAiBaseUrl ?? "https://api.openai.com").TrimEnd('/')}/v1/embeddings";
        var body = new { model = settings.OpenAiEmbeddingModel, input = texts };
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Add("Authorization", $"Bearer {settings.OpenAiApiKey}");
        req.Content = JsonContent.Create(body);
        var resp = await _http.SendAsync(req);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("data").EnumerateArray()
            .Select(d => d.GetProperty("embedding").EnumerateArray()
                .Select(v => v.GetDouble()).ToArray())
            .ToArray();
    }

    private static double[] LocalEmbed(string text)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        var vec = hash.Select(b => (b / 127.5) - 1.0).ToArray();
        var norm = Math.Sqrt(vec.Sum(v => v * v));
        if (norm > 0) for (int i = 0; i < vec.Length; i++) vec[i] /= norm;
        return vec;
    }
}
