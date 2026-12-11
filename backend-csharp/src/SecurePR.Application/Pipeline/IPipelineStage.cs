namespace SecurePR.Application.Pipeline;

public interface IPipelineStage
{
    string Name { get; }
    Task<PipelineContext> ExecuteAsync(PipelineContext context);
}
