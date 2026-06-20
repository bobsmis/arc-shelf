using System.Diagnostics;
using ArcShelf.Core.Models;
using ArcShelf.Core.Repositories;

namespace ArcShelf.Core.Services;

public sealed class LaunchService(IGameRepository games, ILaunchLogRepository launchLog)
{
    public async Task<LaunchLogEntry> LaunchAsync(string gameId, CancellationToken cancellationToken = default)
    {
        var game = await games.GetAsync(gameId, cancellationToken)
            ?? throw new InvalidOperationException("未找到游戏。");

        var baseEntry = new LaunchLogEntry
        {
            Id = Guid.NewGuid().ToString("n"),
            GameId = game.Id,
            Title = game.Title,
            ExecutablePath = game.ExecutablePath,
            Profile = game.Profile,
            Status = "blocked"
        };

        try
        {
            if (string.IsNullOrWhiteSpace(game.ExecutablePath))
            {
                throw new InvalidOperationException("未配置启动文件路径。");
            }

            if (!File.Exists(game.ExecutablePath))
            {
                throw new FileNotFoundException("未找到启动文件。", game.ExecutablePath);
            }

            var process = Process.Start(new ProcessStartInfo
            {
                FileName = game.ExecutablePath,
                WorkingDirectory = Directory.Exists(game.WorkingDirectory)
                    ? game.WorkingDirectory
                    : Path.GetDirectoryName(game.ExecutablePath),
                UseShellExecute = true
            });

            var started = baseEntry with { Status = "started", ProcessId = process?.Id };
            await launchLog.AppendAsync(started, cancellationToken);
            await games.UpsertAsync(game with { LastLaunch = DateTimeOffset.Now.ToString("g") }, cancellationToken);
            return started;
        }
        catch (Exception ex)
        {
            var blocked = baseEntry with { Message = ex.Message };
            await launchLog.AppendAsync(blocked, cancellationToken);
            return blocked;
        }
    }
}
