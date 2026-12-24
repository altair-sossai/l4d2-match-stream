namespace L4D2MatchStream.Hub.Models;

public class MatchTeam
{
    public required string Code { get; init; }

    public required int Score { get; init; }

    public IReadOnlyList<MatchTeamPlayer> Players { get; init; } = [];

    public string Names()
    {
        var names = Players.Select(player => player.Player.Name);

        return string.Join(AppConsts.NameSeparator, names);
    }
}
