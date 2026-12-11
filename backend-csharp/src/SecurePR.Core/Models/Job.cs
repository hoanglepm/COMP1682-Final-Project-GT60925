namespace SecurePR.Core.Models;

public class Job
{
    public string JobId { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Repo { get; set; } = "";
    public int PrNumber { get; set; }
    public string HeadSha { get; set; } = "";
    public string GitHubToken { get; set; } = "";
    public string GitHubHost { get; set; } = "github.com";
    public string ApiBaseUrl { get; set; } = "https://api.github.com";
    public string PayloadJson { get; set; } = "{}";
    public int? CheckRunId { get; set; }
    public string? StatusMode { get; set; }
}
