namespace SecurePR.Core.Models;

public class JobRecord
{
    public string Id { get; set; } = "";
    public string Status { get; set; } = "queued";
    public string CreatedAt { get; set; } = "";
    public string UpdatedAt { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Repo { get; set; } = "";
    public string Host { get; set; } = "github.com";
    public int PrNumber { get; set; }
    public string HeadSha { get; set; } = "";
    public string PrState { get; set; } = "open";
    public Dictionary<string, object?>? Result { get; set; }
    public string? Error { get; set; }
}
