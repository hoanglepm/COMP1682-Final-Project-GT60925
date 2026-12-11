using SecurePR.Core.Models;

namespace SecurePR.Application.Queue;

public interface IQueue
{
    Task EnqueueAsync(Job job);
}
