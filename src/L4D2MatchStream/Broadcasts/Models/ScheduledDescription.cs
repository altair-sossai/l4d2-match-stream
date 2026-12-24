namespace L4D2MatchStream.Broadcasts.Models;

public class ScheduledDescription
{
    public required DateTimeOffset Due { get; init; }

    public required BroadcastDescription Description { get; init; }
}
