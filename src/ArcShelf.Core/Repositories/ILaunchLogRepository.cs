using ArcShelf.Core.Models;

namespace ArcShelf.Core.Repositories;

public interface ILaunchLogRepository
{
    Task<IReadOnlyList<LaunchLogEntry>> ListAsync(CancellationToken cancellationToken = default);
    Task AppendAsync(LaunchLogEntry entry, CancellationToken cancellationToken = default);
}
