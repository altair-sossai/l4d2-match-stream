namespace L4D2MatchStream.Broadcasts.Models;

public class LiveStatus
{
    public bool IsLive { get; init; }

    public DateTimeOffset? StartedAt { get; init; }
}
