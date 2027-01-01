using L4D2MatchStream.Broadcasts.Enums;

namespace L4D2MatchStream.Broadcasts.Models;

public class LiveStatus
{
    public BroadcastStage Stage { get; init; }

    public DateTimeOffset? StartedAt { get; init; }
}
