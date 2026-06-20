using ArcShelf.Core.Models;
using ArcShelf.Core.Repositories;
using Microsoft.Data.Sqlite;

namespace ArcShelf.Data.Sqlite;

public sealed class SqliteLaunchLogRepository(string databasePath) : ILaunchLogRepository
{
    public async Task<IReadOnlyList<LaunchLogEntry>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM LaunchLog ORDER BY RequestedAt DESC LIMIT 100;";

        var entries = new List<LaunchLogEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            entries.Add(ReadEntry(reader));
        }

        return entries;
    }

    public async Task AppendAsync(LaunchLogEntry entry, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO LaunchLog (
                Id, GameId, Title, ExecutablePath, Profile, Status, Message, ProcessId, RequestedAt
            ) VALUES (
                $id, $gameId, $title, $executablePath, $profile, $status, $message, $processId, $requestedAt
            );
            """;

        command.Parameters.AddWithValue("$id", entry.Id);
        command.Parameters.AddWithValue("$gameId", entry.GameId);
        command.Parameters.AddWithValue("$title", entry.Title);
        command.Parameters.AddWithValue("$executablePath", entry.ExecutablePath);
        command.Parameters.AddWithValue("$profile", entry.Profile);
        command.Parameters.AddWithValue("$status", entry.Status);
        command.Parameters.AddWithValue("$message", (object?)entry.Message ?? DBNull.Value);
        command.Parameters.AddWithValue("$processId", (object?)entry.ProcessId ?? DBNull.Value);
        command.Parameters.AddWithValue("$requestedAt", entry.RequestedAt.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        await SqliteSchema.InitializeAsync(databasePath, cancellationToken);
        var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static LaunchLogEntry ReadEntry(SqliteDataReader reader) => new()
    {
        Id = reader.GetString(reader.GetOrdinal("Id")),
        GameId = reader.GetString(reader.GetOrdinal("GameId")),
        Title = reader.GetString(reader.GetOrdinal("Title")),
        ExecutablePath = reader.GetString(reader.GetOrdinal("ExecutablePath")),
        Profile = reader.GetString(reader.GetOrdinal("Profile")),
        Status = reader.GetString(reader.GetOrdinal("Status")),
        Message = reader.IsDBNull(reader.GetOrdinal("Message")) ? null : reader.GetString(reader.GetOrdinal("Message")),
        ProcessId = reader.IsDBNull(reader.GetOrdinal("ProcessId")) ? null : reader.GetInt32(reader.GetOrdinal("ProcessId")),
        RequestedAt = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("RequestedAt")))
    };
}
