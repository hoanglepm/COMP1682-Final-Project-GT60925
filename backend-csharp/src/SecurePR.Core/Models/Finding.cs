namespace SecurePR.Core.Models;

public enum Severity { LOW, MEDIUM, HIGH, CRITICAL }
public enum Confidence { LOW, MEDIUM, HIGH }
public enum OwaspCategory { A01, A02, A03, A04, A05, A06, A07, A08, A09, A10 }

public record Evidence(int Line, string Code);
public record Location(int StartLine, int EndLine);

public record PolicySource(
    string Source,
    int ChunkIndex,
    int TotalChunks,
    double Score,
    string Excerpt
);

public class Finding
{
    public string Title { get; set; } = "";
    public Severity Severity { get; set; }
    public OwaspCategory OwaspTop102025 { get; set; }
    public Confidence Confidence { get; set; }
    public string FilePath { get; set; } = "";
    public Location Location { get; set; } = new(1, 1);
    public List<Evidence> Evidence { get; set; } = [];
    public string Risk { get; set; } = "";
    public string Recommendation { get; set; } = "";
    public string? SafeFixExample { get; set; }
    public List<string> References { get; set; } = [];
    public List<PolicySource>? PolicySources { get; set; }
}
