namespace SecurePR.Core;

public class AppSettings
{
    public string SecurePrIngestSecret { get; set; } = "change_me";
    public string[] GitHubAllowedHosts { get; set; } = ["github.com", "github.boschdevcloud.com"];
    public string QueueProvider { get; set; } = "inproc";
    public int InprocQueueMaxSize { get; set; } = 200;
    public string LlmProvider { get; set; } = "none";
    public double LlmTemperature { get; set; } = 0;
    public int MaxLlmChunks { get; set; } = 5;
    public string? OpenAiApiKey { get; set; }
    public string? OpenAiBaseUrl { get; set; }
    public string? OpenAiModel { get; set; }
    public bool RagEnabled { get; set; } = false;
    public string RagDbPath { get; set; } = "rag.db";
    public int RagTopK { get; set; } = 4;
    public double RagMinScore { get; set; } = 0.22;
    public bool RagAllowLocalEmbeddings { get; set; } = false;
    public int RagQueryMaxChars { get; set; } = 4000;
    public int RagChunkSizeChars { get; set; } = 1200;
    public int RagChunkOverlapChars { get; set; } = 200;
    public string? OpenAiEmbeddingModel { get; set; }
    public int MaxInlineComments { get; set; } = 12;
    public string TokenEncryptionKey { get; set; } = "change_me";
    public string? PublicBaseUrl { get; set; }
    public bool ScanOpenPrsOnConnect { get; set; } = true;
    public int MaxOpenPrsToScan { get; set; } = 20;
    public string ReposDbPath { get; set; } = "repos.db";
    public string JobsDbPath { get; set; } = "jobs.db";
    public bool StatusReportingEnabled { get; set; } = true;
    public string StatusReportingMode { get; set; } = "check_run";
    public string StatusCheckName { get; set; } = "SecurePR AI";
    public string? StatusDetailsUrl { get; set; }
    public string MergeGateMinSeverity { get; set; } = "HIGH";
}
