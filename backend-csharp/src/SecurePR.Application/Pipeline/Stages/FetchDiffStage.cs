using SecurePR.Core;
using SecurePR.Application.Services;

namespace SecurePR.Application.Pipeline.Stages;

public class FetchDiffStage(AppSettings settings) : IPipelineStage
{
    public string Name => "FetchDiffStage";

    private static readonly string[] NoiseSegments = ["node_modules/","dist/","build/",".next/","vendor/"];
    private static readonly string[] NoiseExt = [".lock",".map",".min.js",".png",".jpg",".jpeg",
        ".gif",".ico",".svg",".woff",".woff2",".ttf",".eot",".pdf",".zip",".db",".exe",".node"];
    private static readonly string[] NoiseNames = ["package-lock.json","yarn.lock","pnpm-lock.yaml"];

    private static bool IsNoise(string path)
    {
        var lower = path.ToLowerInvariant();
        return NoiseSegments.Any(s => lower.Contains(s))
            || NoiseNames.Any(n => lower.EndsWith("/" + n) || lower == n)
            || NoiseExt.Any(e => lower.EndsWith(e));
    }

    public async Task<PipelineContext> ExecuteAsync(PipelineContext context)
    {
        var fetcher = new DiffFetcher(context.Job.GitHubToken, context.Job.ApiBaseUrl);
        var allFiles = await fetcher.FetchFilesAsync(context.Job.Owner, context.Job.Repo, context.Job.PrNumber);
        context.Files = allFiles
            .Where(f => !IsNoise(f.TryGetValue("filename", out var fn) ? fn?.ToString() ?? "" : ""))
            .Take(Math.Max(settings.MaxLlmChunks, 1))
            .ToList();
        return context;
    }
}
