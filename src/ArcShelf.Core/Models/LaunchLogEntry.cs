namespace ArcShelf.Core.Models;

public sealed record LaunchLogEntry
{
    public required string Id { get; init; }
    public required string GameId { get; init; }
    public required string Title { get; init; }
    public required string ExecutablePath { get; init; }
    public required string Profile { get; init; }
    public required string Status { get; init; }
    public string? Message { get; init; }
    public int? ProcessId { get; init; }
    public DateTimeOffset RequestedAt { get; init; } = DateTimeOffset.UtcNow;
}
