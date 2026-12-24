namespace L4D2MatchStream.Hub.Models;

public class ServerLive
{
    public required ServerSummary Server { get; init; }

    public LiveBroadcast? Broadcast { get; init; }

    public IReadOnlyList<LivePlayer> Survivors { get; init; } = [];

    public IReadOnlyList<LivePlayer> Infected { get; init; } = [];

    public int HumanPlayers()
    {
        var survivors = Survivors.Count(player => !player.IsBot);
        var infected = Infected.Count(player => !player.IsBot);

        return survivors + infected;
    }
}
