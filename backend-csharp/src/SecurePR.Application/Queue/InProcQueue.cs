using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SecurePR.Application.Pipeline;
using SecurePR.Core;
using SecurePR.Core.Models;
using SecurePR.Infrastructure.Persistence;

namespace SecurePR.Application.Queue;

public class InProcQueue : BackgroundService, IQueue
{
    private readonly Channel<Job> _channel;
    private readonly IServiceProvider _services;
    private readonly ILogger<InProcQueue> _logger;

    public InProcQueue(AppSettings settings, IServiceProvider services, ILogger<InProcQueue> logger)
    {
        _channel = Channel.CreateBounded<Job>(new BoundedChannelOptions(settings.InprocQueueMaxSize)
            { FullMode = BoundedChannelFullMode.Wait });
        _services = services;
        _logger = logger;
    }

    public async Task EnqueueAsync(Job job) => await _channel.Writer.WriteAsync(job);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _channel.Reader.ReadAllAsync(stoppingToken))
            await ProcessJobAsync(job);
    }

    private async Task ProcessJobAsync(Job job)
    {
        using var scope = _services.CreateScope();
        var jobStore = scope.ServiceProvider.GetRequiredService<JobStore>();
        var orchestrator = scope.ServiceProvider.GetRequiredService<PipelineOrchestrator>();
        try
        {
            await jobStore.SetStatusAsync(job.JobId, "running");
            var result = await orchestrator.ExecuteAsync(job);
            await jobStore.SetResultAsync(job.JobId, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Job {JobId} failed", job.JobId);
            await jobStore.SetErrorAsync(job.JobId, ex.Message);
        }
    }
}
