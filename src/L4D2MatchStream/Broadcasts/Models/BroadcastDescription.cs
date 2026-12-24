namespace L4D2MatchStream.Broadcasts.Models;

public record BroadcastDescription
{
    public required string Title { get; init; }

    public required string Text { get; init; }
}
