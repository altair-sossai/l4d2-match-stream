using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Broadcasts;

[TestClass]
public class BroadcastWriterTests
{
    private const string OtherCampaign = "The Parish";
    private const int Played = 60;

    private static readonly DateTimeOffset StartedAt = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
    private static readonly BroadcastPlan Plan = Plans.Of(Plans.Title, BroadcastPrivacy.Public, 60);

    private readonly ServerSummary server = Servers.Live(8, 0, ServerState.Online).Server;

    [TestMethod]
    public void TheTitleHasTheCampaignAndTheServerWhileNoMapHasEnded()
    {
        var description = Writer().Write(Plan, server, StartedAt, []);

        Assert.AreEqual("Dark Carnival | Competitive 1", description.Title);
    }

    [TestMethod]
    public void TheTitleFollowsTheTemplateOfThePlan()
    {
        var plan = Plans.Of("{server} {date} - {campaign}", BroadcastPrivacy.Public, 60);

        var description = Writer().Write(plan, server, StartedAt, []);

        Assert.AreEqual("Competitive 1 2026-12-23 20:00 - Dark Carnival", description.Title);
    }

    [TestMethod]
    public void TheTitleHasTheScoreOfTheGameOnAir()
    {
        var match = Games.Of(7, Servers.Campaign, 812, 640, StartedAt);

        var description = Writer().Write(Plan, server, StartedAt, [match]);

        Assert.AreEqual("Dark Carnival 812 x 640 | Competitive 1", description.Title);
    }

    [TestMethod]
    public void TheScoreOfTheGameBeforeStaysOutOfTheTitle()
    {
        var match = Games.Of(7, OtherCampaign, 812, 640, StartedAt);

        var description = Writer().Write(Plan, server, StartedAt, [match]);

        Assert.AreEqual("Dark Carnival | Competitive 1", description.Title);
    }

    [TestMethod]
    public void TheDescriptionTellsWhoPlayedTheScoreTheMvpAndWhereTheStatisticsAre()
    {
        const string expected = """
            Competitive 1
            https://stats.example.com/servers/competitive-1

            Dark Carnival | 812 x 640
            Team A: Alice, Bob
            Team B: Carol, Dave
            MVP: Carol
            https://stats.example.com/matches/7
            """;

        var match = Games.Of(7, Servers.Campaign, 812, 640, StartedAt);

        var description = Writer().Write(Plan, server, StartedAt, [match]);

        Assert.AreEqual(expected.ReplaceLineEndings("\n"), description.Text);
    }

    [TestMethod]
    public void AGameWithoutAwardsHasNoMvp()
    {
        var match = new MatchDetails
        {
            Id = 7,
            Campaign = Servers.Campaign,
            LastMapAt = StartedAt,
            Url = "/matches/7",
            Teams =
            [
                new MatchTeam
                {
                    Code = "A",
                    Score = 0,
                    Players = [Games.Player("Alice", 0, 300)]
                }
            ]
        };

        var description = Writer().Write(Plan, server, StartedAt, [match]);

        Assert.DoesNotContain("MVP", description.Text);
    }

    [TestMethod]
    public void TheOldestGamesBecomeOneLineEachWhenTheDescriptionWouldNotFit()
    {
        var matches = Enumerable
            .Range(1, Played)
            .Select(number => Games.Of(number, OtherCampaign, number, number, StartedAt.AddHours(number)))
            .Reverse()
            .ToList();

        var description = Writer().Write(Plan, server, StartedAt, matches);
        var detailed = description.Text.Split("MVP: ").Length - 1;

        Assert.IsLessThanOrEqualTo(5000, description.Text.Length);
        Assert.IsGreaterThan(0, detailed);
        Assert.IsLessThan(Played, detailed);
        Assert.Contains("The Parish | 60 x 60\nTeam A: Alice, Bob", description.Text);
        Assert.EndsWith("The Parish | 1 x 1 | https://stats.example.com/matches/1", description.Text);
    }

    [TestMethod]
    public void WhatYouTubeRefusesStaysOutOfTheTitleAndTheDescription()
    {
        var named = new ServerSummary
        {
            Name = "<b>" + new string((char)65, 200) + "</b>",
            State = ServerState.Online
        };

        var description = Writer().Write(Plan, named, StartedAt, []);

        Assert.AreEqual(100, description.Title.Length);
        Assert.DoesNotContain("<", description.Title + description.Text);
        Assert.DoesNotContain(">", description.Title + description.Text);
    }

    private static BroadcastWriter Writer()
    {
        var hubSettings = new HubSettings
        {
            Url = "https://stats.example.com/"
        };

        return new BroadcastWriter(hubSettings);
    }
}
