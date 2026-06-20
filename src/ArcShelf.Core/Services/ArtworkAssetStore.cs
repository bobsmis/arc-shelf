namespace ArcShelf.Core.Services;

public sealed class ArtworkAssetStore(string assetsRoot)
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".webp",
        ".gif",
        ".ico",
        ".svg"
    };

    public async Task<string> ImportAsync(
        string gameId,
        string slot,
        string sourcePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(gameId)) throw new ArgumentException("游戏 ID 不能为空。", nameof(gameId));
        if (string.IsNullOrWhiteSpace(slot)) throw new ArgumentException("美术资源位置不能为空。", nameof(slot));
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("未找到美术资源源文件。", sourcePath);

        var extension = Path.GetExtension(sourcePath);
        if (!SupportedExtensions.Contains(extension))
        {
            throw new InvalidOperationException($"不支持的美术资源类型：{extension}");
        }

        var safeSlot = Sanitize(slot);
        var gameFolder = Path.Combine(assetsRoot, Sanitize(gameId));
        Directory.CreateDirectory(gameFolder);

        var targetPath = Path.Combine(gameFolder, $"{safeSlot}{extension.ToLowerInvariant()}");
        await using var source = File.OpenRead(sourcePath);
        await using var target = File.Create(targetPath);
        await source.CopyToAsync(target, cancellationToken);
        return targetPath;
    }

    private static string Sanitize(string value)
    {
        var chars = value
            .Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '-')
            .ToArray();
        var sanitized = new string(chars).Trim('-');
        return string.IsNullOrWhiteSpace(sanitized) ? "asset" : sanitized;
    }
}
