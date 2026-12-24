namespace L4D2MatchStream.Broadcasts.Models;

public class Broadcast
{
    public string? Id { get; init; }

    public DateTimeOffset? ScheduledAt { get; init; }

    public required string IngestUrl { get; init; }
}
