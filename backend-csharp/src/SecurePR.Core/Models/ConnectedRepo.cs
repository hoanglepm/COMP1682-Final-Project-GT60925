namespace SecurePR.Core.Models;

public class ConnectedRepoSafe
{
    public string Id { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string Host { get; set; } = "github.com";
    public bool WebhookConfigured { get; set; }
    public string LastSync { get; set; } = "";
    public string Status { get; set; } = "active";
}

public class ConnectedRepoRow
{
    public string Id { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string Host { get; set; } = "github.com";
    public string EncryptedToken { get; set; } = "";
    public int? WebhookId { get; set; }
    public string Status { get; set; } = "active";
    public string CreatedAt { get; set; } = "";
    public string? LastSync { get; set; }
}
