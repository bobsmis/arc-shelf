using ArcShelf.Core.Models;
using ArcShelf.Core.Repositories;

namespace ArcShelf.Core.Services;

public sealed class GameLibraryService(IGameRepository games)
{
    public static GameRecord CreateDefault(string title = "新游戏")
    {
        var normalizedTitle = string.IsNullOrWhiteSpace(title) ? "新游戏" : title.Trim();
        var id = Slugify(normalizedTitle);
        return new GameRecord
        {
            Id = $"{id}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds():x}",
            Title = normalizedTitle,
            Type = "第三方游戏",
            Engine = "自定义",
            Status = "本地",
            PlayTime = "0h",
            ExecutablePath = "",
            WorkingDirectory = "",
            Profile = "默认",
            Source = "",
            LastLaunch = "从未启动",
            Motif = "crystal",
            Artwork = new ArtworkResource(
                "key-art/custom-cover.svg",
                "wide/custom-hero.svg",
                "icons/custom.ico",
                "#ffb038",
                "#e8d4ff",
                "#0a0a14")
        };
    }

    public Task<IReadOnlyList<GameRecord>> ListAsync(CancellationToken cancellationToken = default)
    {
        return games.ListAsync(cancellationToken);
    }

    public async Task<GameRecord> SaveAsync(GameRecord game, CancellationToken cancellationToken = default)
    {
        Validate(game);
        var next = game with { UpdatedAt = DateTimeOffset.UtcNow };
        await games.UpsertAsync(next, cancellationToken);
        return next;
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("游戏 ID 不能为空。", nameof(id));
        }

        return games.DeleteAsync(id, cancellationToken);
    }

    private static void Validate(GameRecord game)
    {
        if (string.IsNullOrWhiteSpace(game.Id)) throw new ArgumentException("游戏 ID 不能为空。", nameof(game));
        if (string.IsNullOrWhiteSpace(game.Title)) throw new ArgumentException("游戏标题不能为空。", nameof(game));
        if (string.IsNullOrWhiteSpace(game.Type)) throw new ArgumentException("游戏类型不能为空。", nameof(game));
        if (game.Artwork is null) throw new ArgumentException("美术资源元数据不能为空。", nameof(game));
    }

    private static string Slugify(string value)
    {
        var chars = value
            .Trim()
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();
        var slug = new string(chars).Trim('-');
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return string.IsNullOrWhiteSpace(slug) ? "game" : slug;
    }
}
