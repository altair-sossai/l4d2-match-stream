using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public static class Servers
{
    public const string Address = "203.0.113.10:27015";
    public const string Name = "Competitive 1";
    public const string Campaign = "Dark Carnival";

    public static ServerLive LiveOf(string name, string address)
    {
        var live = Live(8, 0, ServerState.Online);

        return new ServerLive
        {
            Server = new ServerSummary
            {
                Name = name,
                Address = address,
                State = live.Server.State,
                Campaign = live.Server.Campaign
            },
            Survivors = live.Survivors,
            Infected = live.Infected
        };
    }

    public static ServerLive LiveWithDelay(int seconds)
    {
        var live = Live(8, 0, ServerState.Online);

        return new ServerLive
        {
            Server = live.Server,
            Broadcast = new LiveBroadcast
            {
                DelayInSeconds = seconds
            },
            Survivors = live.Survivors,
            Infected = live.Infected
        };
    }

    public static ServerLive Live(int humans, int bots, ServerState state)
    {
        var survivors = Enumerable.Range(0, humans).Select(_ => new LivePlayer { IsBot = false });
        var infected = Enumerable.Range(0, bots).Select(_ => new LivePlayer { IsBot = true });

        return new ServerLive
        {
            Server = new ServerSummary
            {
                Name = Name,
                Address = Address,
                State = state,
                Campaign = Campaign
            },
            Survivors = survivors.ToList(),
            Infected = infected.ToList()
        };
    }
}
