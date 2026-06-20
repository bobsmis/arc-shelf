using Microsoft.Data.Sqlite;

namespace ArcShelf.Data.Sqlite;

public static class SqliteSchema
{
    public static async Task InitializeAsync(string databasePath, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath) ?? ".");
        await using var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS Games (
                Id TEXT PRIMARY KEY NOT NULL,
                Title TEXT NOT NULL,
                Type TEXT NOT NULL,
                Engine TEXT NOT NULL,
                Status TEXT NOT NULL,
                PlayTime TEXT NOT NULL,
                ExecutablePath TEXT NOT NULL,
                WorkingDirectory TEXT NOT NULL,
                Profile TEXT NOT NULL,
                Source TEXT NOT NULL,
                LastLaunch TEXT NOT NULL,
                Motif TEXT NOT NULL,
                Cover TEXT NOT NULL,
                Banner TEXT NOT NULL,
                Icon TEXT NOT NULL,
                PalettePrimary TEXT NOT NULL,
                PaletteSecondary TEXT NOT NULL,
                PaletteBackground TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS LaunchLog (
                Id TEXT PRIMARY KEY NOT NULL,
                GameId TEXT NOT NULL,
                Title TEXT NOT NULL,
                ExecutablePath TEXT NOT NULL,
                Profile TEXT NOT NULL,
                Status TEXT NOT NULL,
                Message TEXT NULL,
                ProcessId INTEGER NULL,
                RequestedAt TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_Games_Title ON Games(Title);
            CREATE INDEX IF NOT EXISTS IX_LaunchLog_RequestedAt ON LaunchLog(RequestedAt DESC);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
