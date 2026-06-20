using ArcShelf.Core.Models;

namespace ArcShelf.Core.Repositories;

public interface IGameRepository
{
    Task<IReadOnlyList<GameRecord>> ListAsync(CancellationToken cancellationToken = default);
    Task<GameRecord?> GetAsync(string id, CancellationToken cancellationToken = default);
    Task UpsertAsync(GameRecord game, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
