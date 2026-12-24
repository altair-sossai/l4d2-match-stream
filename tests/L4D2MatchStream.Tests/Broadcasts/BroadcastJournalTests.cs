using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Broadcasts;

[TestClass]
public class BroadcastJournalTests
{
    private const string OtherCampaign = "The Parish";
    private const string Scored = "Dark Carnival 812 x 640 | Competitive 1";

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Delay = TimeSpan.FromMinutes(2);
    private static readonly BroadcastPlan Plan = Plans.Of(Plans.Title, BroadcastPrivacy.Public, 120);

    private static readonly Broadcast Broadcast = new()
    {
        Id = "broadcast-1",
        IngestUrl = FakeBroadcastService.IngestUrl
    };

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 23, 20, 0, 0, TimeSpan.Zero));
    private readonly FakeHubClient hub = new();
    private readonly FakeBroadcastService broadcasts = new();
    private readonly ServerLive live = Servers.Live(8, 0, ServerState.Online);

    [TestMethod]
    public async Task TheScoreReachesTheTitleAsLateAsTheVideo()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        MapEnds(7, Servers.Campaign);

        await FollowAsync(journal, Minute + Delay - Second);

        Assert.IsEmpty(broadcasts.Updates);

        await FollowAsync(journal, Second + Second);

        Assert.AreEqual(Scored, broadcasts.Updates.Single().Title);
        Assert.Contains("MVP: " + Games.Mvp, broadcasts.Updates.Single().Text);
    }

    [TestMethod]
    public async Task WhatDidNotChangeIsNeitherReadNorSentAgain()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        MapEnds(7, Servers.Campaign);

        await FollowAsync(journal, TimeSpan.FromMinutes(10));

        Assert.HasCount(1, broadcasts.Updates);
        Assert.AreEqual(1, hub.MatchReads);
    }

    [TestMethod]
    public async Task TheMatchesReadAreTheOnesOfTheServerOfThePlan()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        await FollowAsync(journal, Minute);
        await journal.CloseAsync(Broadcast, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { Plans.Server, Plans.Server }, hub.MatchesAsked);
    }

    [TestMethod]
    public async Task AGameThatEndedBeforeTheBroadcastStaysOut()
    {
        var journal = Journal();

        hub.Matches.Add(Games.Of(6, Servers.Campaign, 812, 640, time.GetUtcNow() - Minute));

        journal.Open(live.Server, Plan, Delay);

        await FollowAsync(journal, TimeSpan.FromMinutes(10));

        Assert.IsEmpty(broadcasts.Updates);
    }

    [TestMethod]
    public async Task TheTitleFollowsTheCampaignOnAir()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        var next = new ServerLive
        {
            Server = new ServerSummary
            {
                Name = Servers.Name,
                State = ServerState.Online,
                Campaign = OtherCampaign
            }
        };

        await journal.FollowAsync(Broadcast, next, CancellationToken.None);
        await FollowAsync(journal, Delay + Second);

        Assert.AreEqual("The Parish | Competitive 1", broadcasts.Updates.Single().Title);
    }

    [TestMethod]
    public async Task AChangeThatYouTubeRefusesIsSentAgain()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        MapEnds(7, Servers.Campaign);

        broadcasts.FailsToUpdate = true;

        await FollowAsync(journal, TimeSpan.FromMinutes(5));

        Assert.IsEmpty(broadcasts.Updates);

        broadcasts.FailsToUpdate = false;

        await FollowAsync(journal, Minute);

        Assert.AreEqual(Scored, broadcasts.Updates.Single().Title);
    }

    [TestMethod]
    public async Task ASiteThatCannotBeReachedKeepsWhatWasAlreadyRead()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        MapEnds(7, Servers.Campaign);

        await FollowAsync(journal, TimeSpan.FromMinutes(4));

        hub.IsOffline = true;

        await FollowAsync(journal, TimeSpan.FromMinutes(10));

        Assert.AreEqual(Scored, broadcasts.Updates.Single().Title);
    }

    [TestMethod]
    public async Task ClosingSendsWhatIsKnownWithoutWaiting()
    {
        var journal = Journal();

        journal.Open(live.Server, Plan, Delay);

        MapEnds(7, Servers.Campaign);

        await journal.CloseAsync(Broadcast, CancellationToken.None);

        Assert.AreEqual(Scored, broadcasts.Updates.Single().Title);
    }

    private void MapEnds(int id, string campaign)
    {
        hub.Matches.Add(Games.Of(id, campaign, 812, 640, time.GetUtcNow() + Second));
    }

    private async Task FollowAsync(BroadcastJournal journal, TimeSpan duration)
    {
        var ticks = (int)(duration / Second);

        for (var tick = 0; tick < ticks; tick++)
        {
            time.Advance(Second);

            await journal.FollowAsync(Broadcast, live, CancellationToken.None);
        }
    }

    private BroadcastJournal Journal()
    {
        var hubSettings = new HubSettings
        {
            Url = "https://stats.example.com",
            MatchesInterval = Minute
        };

        var writer = new BroadcastWriter(hubSettings);

        return new BroadcastJournal(hub, broadcasts, writer, hubSettings, time, NullLogger<BroadcastJournal>.Instance);
    }
}
