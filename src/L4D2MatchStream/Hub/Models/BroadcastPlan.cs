using L4D2MatchStream.Broadcasts.Enums;

namespace L4D2MatchStream.Hub.Models;

public class BroadcastPlan
{
    public required string Server { get; init; }

    public required bool Enabled { get; init; }

    public required string Title { get; init; }

    public required BroadcastPrivacy Privacy { get; init; }

    public required int MinimumPlayers { get; init; }

    public required int StartAfterSeconds { get; init; }

    public required int StopAfterSeconds { get; init; }

    public required int DelayInSeconds { get; init; }
}
