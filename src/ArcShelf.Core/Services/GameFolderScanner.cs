using ArcShelf.Core.Models;

namespace ArcShelf.Core.Services;

public sealed class GameFolderScanner
{
    private static readonly HashSet<string> LaunchExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe",
        ".bat",
        ".cmd",
        ".url"
    };

    public async Task<IReadOnlyList<GameRecord>> ScanAsync(
        string folderPath,
        int maxDepth = 3,
        int maxResults = 80,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            throw new ArgumentException("文件夹路径不能为空。", nameof(folderPath));
        }

        if (!Directory.Exists(folderPath))
        {
            throw new DirectoryNotFoundException(folderPath);
        }

        var root = Path.GetFullPath(folderPath);
        var found = new List<GameRecord>();
        var queue = new Queue<(string Path, int Depth)>();
        queue.Enqueue((root, 0));

        while (queue.Count > 0 && found.Count < maxResults)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = queue.Dequeue();

            foreach (var directory in EnumerateDirectories(current.Path))
            {
                if (current.Depth < maxDepth && !Path.GetFileName(directory).StartsWith(".", StringComparison.Ordinal))
                {
                    queue.Enqueue((directory, current.Depth + 1));
                }
            }

            foreach (var file in EnumerateFiles(current.Path))
            {
                if (found.Count >= maxResults) break;
                if (!LaunchExtensions.Contains(Path.GetExtension(file))) continue;

                var title = Path.GetFileNameWithoutExtension(file).Replace('-', ' ').Replace('_', ' ').Trim();
                var game = GameLibraryService.CreateDefault(string.IsNullOrWhiteSpace(title) ? Path.GetFileName(file) : title);
                found.Add(game with
                {
                    Type = Path.GetExtension(file).Equals(".url", StringComparison.OrdinalIgnoreCase)
                        ? "外部平台"
                        : "第三方游戏",
                    Engine = ExecutableKind(file),
                    Status = "已导入",
                    ExecutablePath = file,
                    WorkingDirectory = Path.GetDirectoryName(file) ?? root,
                    Source = root,
                    Profile = "导入"
                });
            }
        }

        await Task.CompletedTask;
        return found;
    }

    private static IEnumerable<string> EnumerateDirectories(string path)
    {
        try
        {
            return Directory.EnumerateDirectories(path).ToArray();
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    private static IEnumerable<string> EnumerateFiles(string path)
    {
        try
        {
            return Directory.EnumerateFiles(path).ToArray();
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    private static string ExecutableKind(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".exe" => "Windows 可执行文件",
            ".bat" or ".cmd" => "Windows 脚本",
            ".url" => "快捷方式",
            _ => "自定义"
        };
    }
}
