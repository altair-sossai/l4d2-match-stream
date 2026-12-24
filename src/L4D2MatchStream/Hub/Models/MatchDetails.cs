namespace L4D2MatchStream.Hub.Models;

public class MatchDetails
{
    public required int Id { get; init; }

    public string? Campaign { get; init; }

    public required DateTimeOffset LastMapAt { get; init; }

    public IReadOnlyList<MatchTeam> Teams { get; init; } = [];

    public required string Url { get; init; }

    public string Score()
    {
        var scores = Teams.Select(team => team.Score);

        return string.Join(AppConsts.ScoreSeparator, scores);
    }

    public string Headline()
    {
        string?[] parts = [Campaign, Score()];

        var present = parts.Where(part => !string.IsNullOrEmpty(part));

        return string.Join(AppConsts.PartSeparator, present);
    }

    public MatchTeamPlayer? Mvp()
    {
        return Teams
            .SelectMany(team => team.Players)
            .Where(player => player.Statistics.Awards() > 0)
            .OrderByDescending(player => player.Statistics.Awards())
            .ThenByDescending(player => player.Statistics.SiDamage)
            .FirstOrDefault();
    }
}
