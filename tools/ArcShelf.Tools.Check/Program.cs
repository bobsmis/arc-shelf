using ArcShelf.Core.Models;
using ArcShelf.Core.Repositories;
using ArcShelf.Core.Seed;
using ArcShelf.Core.Services;

var games = new InMemoryGameRepository(SeedLibrary.Create());
var launchLog = new InMemoryLaunchLogRepository();
var library = new GameLibraryService(games);
var launcher = new LaunchService(games, launchLog);

var allGames = await library.ListAsync();
Require(allGames.Count == 0, "Seed library should start empty.");

var first = await library.SaveAsync(GameLibraryService.CreateDefault("Core Check Game"));
var saved = await library.SaveAsync(first with { Status = "Verified" });
Require(saved.Status == "Verified", "GameLibraryService must save updates.");

var launch = await launcher.LaunchAsync(first.Id);
Require(launch.Status == "blocked", "Missing demo executable should be blocked safely.");
Require((await launchLog.ListAsync()).Count == 1, "Launch attempts must be logged.");

Console.WriteLine("ArcShelf.Core checks passed.");

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

internal sealed class InMemoryGameRepository(IEnumerable<GameRecord> seed) : IGameRepository
{
    private readonly Dictionary<string, GameRecord> _games = seed.ToDictionary(game => game.Id);

    public Task<IReadOnlyList<GameRecord>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<GameRecord>>(_games.Values.OrderBy(game => game.Title).ToList());
    }

    public Task<GameRecord?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _games.TryGetValue(id, out var game);
        return Task.FromResult(game);
    }

    public Task UpsertAsync(GameRecord game, CancellationToken cancellationToken = default)
    {
        _games[game.Id] = game;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        _games.Remove(id);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryLaunchLogRepository : ILaunchLogRepository
{
    private readonly List<LaunchLogEntry> _entries = [];

    public Task<IReadOnlyList<LaunchLogEntry>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<LaunchLogEntry>>(_entries);
    }

    public Task AppendAsync(LaunchLogEntry entry, CancellationToken cancellationToken = default)
    {
        _entries.Insert(0, entry);
        return Task.CompletedTask;
    }
}
