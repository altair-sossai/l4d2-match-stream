namespace L4D2MatchStream.Hub.Models;

public class MatchTeamPlayer
{
    public required MatchPlayer Player { get; init; }

    public required MatchPlayerStatistics Statistics { get; init; }
}
