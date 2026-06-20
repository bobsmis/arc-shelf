using ArcShelf.Core.Services;
using ArcShelf.Data.Sqlite;
using Microsoft.Data.Sqlite;

var databasePath = Path.Combine(Path.GetTempPath(), $"arc-shelf-check-{Guid.NewGuid():n}.db");
var backupPath = Path.Combine(Path.GetTempPath(), $"arc-shelf-backup-{Guid.NewGuid():n}.db");
var scanPath = Path.Combine(Path.GetTempPath(), $"arc-shelf-scan-{Guid.NewGuid():n}");
var assetSourcePath = Path.Combine(Path.GetTempPath(), $"arc-shelf-cover-{Guid.NewGuid():n}.png");
var assetRoot = Path.Combine(Path.GetTempPath(), $"arc-shelf-assets-{Guid.NewGuid():n}");

try
{
    await ArcShelfDatabase.EnsureSeededAsync(databasePath);

    var games = new SqliteGameRepository(databasePath);
    var logs = new SqliteLaunchLogRepository(databasePath);
    var library = new GameLibraryService(games);
    var launcher = new LaunchService(games, logs);

    var allGames = await library.ListAsync();
    Require(allGames.Count == 0, "SQLite seed should start with an empty library.");

    var first = await library.SaveAsync(GameLibraryService.CreateDefault("SQLite Launch Check"));
    await library.SaveAsync(first with { Status = "SQLite verified" });
    var reloaded = await games.GetAsync(first.Id);
    Require(reloaded?.Status == "SQLite verified", "SQLite repository should persist game updates.");

    var created = await library.SaveAsync(GameLibraryService.CreateDefault("SQLite CRUD Test"));
    Require(await games.GetAsync(created.Id) is not null, "SQLite repository should persist new games.");
    await File.WriteAllTextAsync(assetSourcePath, "placeholder image bytes");
    var assetStore = new ArtworkAssetStore(assetRoot);
    var storedCover = await assetStore.ImportAsync(created.Id, "cover", assetSourcePath);
    Require(File.Exists(storedCover), "Artwork import should copy the selected cover file.");
    var artworkUpdated = await library.SaveAsync(created with { Artwork = created.Artwork with { Cover = storedCover } });
    Require((await games.GetAsync(artworkUpdated.Id))?.Artwork.Cover == storedCover, "SQLite repository should persist imported artwork paths.");
    await library.DeleteAsync(created.Id);
    Require(await games.GetAsync(created.Id) is null, "SQLite repository should delete games.");

    Directory.CreateDirectory(scanPath);
    var executablePath = Path.Combine(scanPath, "Scanned_Game.exe");
    await File.WriteAllTextAsync(executablePath, "placeholder");
    var scanner = new GameFolderScanner();
    var scanned = await scanner.ScanAsync(scanPath);
    Require(scanned.Count == 1, "Folder scanner should find one launch target.");
    var imported = await library.SaveAsync(scanned[0]);
    Require((await games.GetAsync(imported.Id))?.ExecutablePath == executablePath, "Scanned game should be saved to SQLite.");

    await ArcShelfDatabase.BackupAsync(databasePath, backupPath);
    Require(File.Exists(backupPath), "Backup database file should be created.");
    await library.DeleteAsync(imported.Id);
    Require(await games.GetAsync(imported.Id) is null, "Imported game should be deleted before restore.");
    var preservedPath = await ArcShelfDatabase.RestoreAsync(databasePath, backupPath);
    SqliteConnection.ClearAllPools();
    var restoredGames = new SqliteGameRepository(databasePath);
    Require((await restoredGames.GetAsync(imported.Id)) is not null, "Restored database should contain backed up game.");
    Require(preservedPath is not null && File.Exists(preservedPath), "Restore should preserve the previous database.");

    var launch = await launcher.LaunchAsync(first.Id);
    Require(launch.Status == "blocked", "Demo executable should be blocked safely.");
    Require((await logs.ListAsync()).Count == 1, "SQLite launch log should persist launch attempts.");

    Console.WriteLine("ArcShelf.SQLite checks passed.");
}
finally
{
    SqliteConnection.ClearAllPools();
    DeleteIfExists(databasePath);
    DeleteIfExists(backupPath);
    DeleteIfExists(assetSourcePath);
    foreach (var preserved in Directory.EnumerateFiles(Path.GetDirectoryName(databasePath) ?? ".", $"{Path.GetFileName(databasePath)}.before-restore-*"))
    {
        DeleteIfExists(preserved);
    }
    DeleteIfExists($"{databasePath}-wal");
    DeleteIfExists($"{databasePath}-shm");
    if (Directory.Exists(scanPath))
    {
        Directory.Delete(scanPath, recursive: true);
    }
    if (Directory.Exists(assetRoot))
    {
        Directory.Delete(assetRoot, recursive: true);
    }
}

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void DeleteIfExists(string path)
{
    if (File.Exists(path))
    {
        File.Delete(path);
    }
}
