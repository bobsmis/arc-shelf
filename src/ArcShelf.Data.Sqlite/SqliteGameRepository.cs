using ArcShelf.Core.Models;
using ArcShelf.Core.Repositories;
using Microsoft.Data.Sqlite;

namespace ArcShelf.Data.Sqlite;

public sealed class SqliteGameRepository(string databasePath) : IGameRepository
{
    public async Task<IReadOnlyList<GameRecord>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Games ORDER BY Title COLLATE NOCASE;";

        var games = new List<GameRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            games.Add(ReadGame(reader));
        }

        return games;
    }

    public async Task<GameRecord?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Games WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadGame(reader) : null;
    }

    public async Task UpsertAsync(GameRecord game, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Games (
                Id, Title, Type, Engine, Status, PlayTime, ExecutablePath, WorkingDirectory,
                Profile, Source, LastLaunch, Motif, Cover, Banner, Icon, PalettePrimary,
                PaletteSecondary, PaletteBackground, UpdatedAt
            ) VALUES (
                $id, $title, $type, $engine, $status, $playTime, $executablePath, $workingDirectory,
                $profile, $source, $lastLaunch, $motif, $cover, $banner, $icon, $palettePrimary,
                $paletteSecondary, $paletteBackground, $updatedAt
            )
            ON CONFLICT(Id) DO UPDATE SET
                Title = excluded.Title,
                Type = excluded.Type,
                Engine = excluded.Engine,
                Status = excluded.Status,
                PlayTime = excluded.PlayTime,
                ExecutablePath = excluded.ExecutablePath,
                WorkingDirectory = excluded.WorkingDirectory,
                Profile = excluded.Profile,
                Source = excluded.Source,
                LastLaunch = excluded.LastLaunch,
                Motif = excluded.Motif,
                Cover = excluded.Cover,
                Banner = excluded.Banner,
                Icon = excluded.Icon,
                PalettePrimary = excluded.PalettePrimary,
                PaletteSecondary = excluded.PaletteSecondary,
                PaletteBackground = excluded.PaletteBackground,
                UpdatedAt = excluded.UpdatedAt;
            """;

        BindGame(command, game);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Games WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        await SqliteSchema.InitializeAsync(databasePath, cancellationToken);
        var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static void BindGame(SqliteCommand command, GameRecord game)
    {
        command.Parameters.AddWithValue("$id", game.Id);
        command.Parameters.AddWithValue("$title", game.Title);
        command.Parameters.AddWithValue("$type", game.Type);
        command.Parameters.AddWithValue("$engine", game.Engine);
        command.Parameters.AddWithValue("$status", game.Status);
        command.Parameters.AddWithValue("$playTime", game.PlayTime);
        command.Parameters.AddWithValue("$executablePath", game.ExecutablePath);
        command.Parameters.AddWithValue("$workingDirectory", game.WorkingDirectory);
        command.Parameters.AddWithValue("$profile", game.Profile);
        command.Parameters.AddWithValue("$source", game.Source);
        command.Parameters.AddWithValue("$lastLaunch", game.LastLaunch);
        command.Parameters.AddWithValue("$motif", game.Motif);
        command.Parameters.AddWithValue("$cover", game.Artwork.Cover);
        command.Parameters.AddWithValue("$banner", game.Artwork.Banner);
        command.Parameters.AddWithValue("$icon", game.Artwork.Icon);
        command.Parameters.AddWithValue("$palettePrimary", game.Artwork.PalettePrimary);
        command.Parameters.AddWithValue("$paletteSecondary", game.Artwork.PaletteSecondary);
        command.Parameters.AddWithValue("$paletteBackground", game.Artwork.PaletteBackground);
        command.Parameters.AddWithValue("$updatedAt", game.UpdatedAt.ToString("O"));
    }

    private static GameRecord ReadGame(SqliteDataReader reader) => new()
    {
        Id = reader.GetString(reader.GetOrdinal("Id")),
        Title = reader.GetString(reader.GetOrdinal("Title")),
        Type = reader.GetString(reader.GetOrdinal("Type")),
        Engine = reader.GetString(reader.GetOrdinal("Engine")),
        Status = reader.GetString(reader.GetOrdinal("Status")),
        PlayTime = reader.GetString(reader.GetOrdinal("PlayTime")),
        ExecutablePath = reader.GetString(reader.GetOrdinal("ExecutablePath")),
        WorkingDirectory = reader.GetString(reader.GetOrdinal("WorkingDirectory")),
        Profile = reader.GetString(reader.GetOrdinal("Profile")),
        Source = reader.GetString(reader.GetOrdinal("Source")),
        LastLaunch = reader.GetString(reader.GetOrdinal("LastLaunch")),
        Motif = reader.GetString(reader.GetOrdinal("Motif")),
        Artwork = new ArtworkResource(
            reader.GetString(reader.GetOrdinal("Cover")),
            reader.GetString(reader.GetOrdinal("Banner")),
            reader.GetString(reader.GetOrdinal("Icon")),
            reader.GetString(reader.GetOrdinal("PalettePrimary")),
            reader.GetString(reader.GetOrdinal("PaletteSecondary")),
            reader.GetString(reader.GetOrdinal("PaletteBackground"))),
        UpdatedAt = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("UpdatedAt")))
    };
}
