namespace ArcShelf.Core.Models;

public sealed record GameRecord
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Type { get; init; }
    public required string Engine { get; init; }
    public required string Status { get; init; }
    public required string PlayTime { get; init; }
    public required string ExecutablePath { get; init; }
    public required string WorkingDirectory { get; init; }
    public required string Profile { get; init; }
    public required string Source { get; init; }
    public required string LastLaunch { get; init; }
    public required string Motif { get; init; }
    public required ArtworkResource Artwork { get; init; }
    public DateTimeOffset UpdatedAt { get; init; } = DateTimeOffset.UtcNow;
}
