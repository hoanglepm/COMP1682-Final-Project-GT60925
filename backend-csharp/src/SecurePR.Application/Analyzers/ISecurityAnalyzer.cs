using SecurePR.Core.Models;

namespace SecurePR.Application.Analyzers;

public interface ISecurityAnalyzer
{
    string Name { get; }
    Task<List<Finding>> AnalyzeAsync(string filePath, string content);
}
