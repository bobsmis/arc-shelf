using ArcShelf.Core.Seed;
using Microsoft.Data.Sqlite;

namespace ArcShelf.Data.Sqlite;

public static class ArcShelfDatabase
{
    public const string DatabaseFileName = "arc-shelf.db";

    public static string DefaultPath
    {
        get
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ArcShelf");
            return Path.Combine(folder, DatabaseFileName);
        }
    }

    public static async Task EnsureSeededAsync(string databasePath, CancellationToken cancellationToken = default)
    {
        await SqliteSchema.InitializeAsync(databasePath, cancellationToken);

        var repository = new SqliteGameRepository(databasePath);
        var existing = await repository.ListAsync(cancellationToken);
        if (existing.Count > 0) return;

        foreach (var game in SeedLibrary.Create())
        {
            await repository.UpsertAsync(game, cancellationToken);
        }
    }

    public static async Task BackupAsync(
        string databasePath,
        string backupPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            throw new ArgumentException("备份路径不能为空。", nameof(backupPath));
        }

        await EnsureSeededAsync(databasePath, cancellationToken);
        await CheckpointAsync(databasePath, cancellationToken);

        Directory.CreateDirectory(Path.GetDirectoryName(backupPath) ?? ".");
        File.Copy(databasePath, backupPath, overwrite: true);
    }

    public static async Task<string?> RestoreAsync(
        string databasePath,
        string backupPath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(backupPath))
        {
            throw new FileNotFoundException("未找到备份数据库。", backupPath);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(databasePath) ?? ".");
        SqliteConnection.ClearAllPools();

        string? preservedPath = null;
        if (File.Exists(databasePath))
        {
            preservedPath = $"{databasePath}.before-restore-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
            File.Copy(databasePath, preservedPath, overwrite: true);
        }

        DeleteSidecars(databasePath);
        File.Copy(backupPath, databasePath, overwrite: true);
        await SqliteSchema.InitializeAsync(databasePath, cancellationToken);
        return preservedPath;
    }

    private static async Task CheckpointAsync(string databasePath, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        await command.ExecuteNonQueryAsync(cancellationToken);
        SqliteConnection.ClearAllPools();
    }

    private static void DeleteSidecars(string databasePath)
    {
        DeleteIfExists($"{databasePath}-wal");
        DeleteIfExists($"{databasePath}-shm");
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
