using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public static class Games
{
    public const string Mvp = "Carol";

    public static MatchDetails Of(int id, string campaign, int teamAScore, int teamBScore, DateTimeOffset lastMapAt)
    {
        return new MatchDetails
        {
            Id = id,
            Campaign = campaign,
            LastMapAt = lastMapAt,
            Url = "/matches/" + id,
            Teams =
            [
                new MatchTeam
                {
                    Code = "A",
                    Score = teamAScore,
                    Players = [Player("Alice", 2, 900), Player("Bob", 0, 1500)]
                },
                new MatchTeam
                {
                    Code = "B",
                    Score = teamBScore,
                    Players = [Player(Mvp, 2, 1200), Player("Dave", 1, 2000)]
                }
            ]
        };
    }

    public static MatchTeamPlayer Player(string name, int awards, int siDamage)
    {
        return new MatchTeamPlayer
        {
            Player = new MatchPlayer
            {
                Name = name
            },
            Statistics = new MatchPlayerStatistics
            {
                MvpSiDamage = awards,
                SiDamage = siDamage
            }
        };
    }
}
