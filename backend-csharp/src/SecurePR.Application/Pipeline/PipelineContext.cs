using SecurePR.Core.Models;

namespace SecurePR.Application.Pipeline;

public class PipelineContext(Job job)
{
    public Job Job { get; } = job;
    public List<Dictionary<string, object?>> Files { get; set; } = [];
    public List<Finding> Findings { get; set; } = [];
    public List<string> RagStatuses { get; set; } = [];
    public string OverallSeverity { get; set; } = "LOW";
    public bool ShouldFail { get; set; }
    public Dictionary<string, object?> Metadata { get; set; } = [];
}
