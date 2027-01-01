using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Publishing;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Broadcasts;

[TestClass]
public class BroadcastAnnouncerTests
{
    private static readonly TimeSpan Second = Clock.Second;

    private static readonly Broadcast Broadcast = new()
    {
        Id = "broadcast-1",
        IngestUrl = FakeBroadcastService.IngestUrl
    };

    private static readonly Broadcast WithoutVideo = new()
    {
        IngestUrl = FakeBroadcastService.IngestUrl
    };

    private readonly FakeTimeProvider time = new(Clock.Start);
    private readonly FakeHubClient hub = new();
    private readonly FakeBroadcastService broadcasts = new();
    private readonly FakeStreamPublisher publisher = new();

    [TestMethod]
    public async Task TheSiteIsNotToldWhileYouTubeDoesNotPlayTheBroadcast()
    {
        var announcer = Announcer();

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval + AppConsts.OnAirReportInterval);

        Assert.IsEmpty(hub.OnAir);
    }

    [TestMethod]
    public async Task TheSiteIsToldTheVideoOnceYouTubePlaysTheBroadcast()
    {
        var announcer = Announcer();

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        Assert.AreEqual("broadcast-1", hub.OnAir.Single().VideoId);
    }

    [TestMethod]
    public async Task YouTubeIsAskedOnceToAllowTheBroadcastOnOtherSitesWhenItGoesOnTheAir()
    {
        var announcer = Announcer();

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        Assert.IsEmpty(broadcasts.AllowedOnOtherSites);

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval + AppConsts.OnAirReportInterval + Second);

        Assert.AreEqual("broadcast-1", broadcasts.AllowedOnOtherSites.Single());
    }

    [TestMethod]
    public async Task TheSiteIsToldTheVideoEvenWhenYouTubeDoesNotAllowItOnOtherSites()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.FailsToAllowOnOtherSites = true;

        await FollowAsync(announcer, Broadcast, Second);

        Assert.AreEqual("broadcast-1", hub.OnAir.Single().VideoId);
    }

    [TestMethod]
    public async Task YouTubeIsAskedAgainAtTheNextReportAfterARefusalUntilItAccepts()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.FailsToAllowOnOtherSites = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        broadcasts.FailsToAllowOnOtherSites = false;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval + AppConsts.OnAirReportInterval);

        Assert.AreEqual(2, broadcasts.AllowOnOtherSitesTries);
        Assert.AreEqual("broadcast-1", broadcasts.AllowedOnOtherSites.Single());
    }

    [TestMethod]
    public async Task YouTubeIsNotAskedForeverWhenItKeepsRefusing()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.FailsToAllowOnOtherSites = true;

        for (var report = 0; report < AppConsts.EmbedTries + 3; report++)
            await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        Assert.AreEqual(AppConsts.EmbedTries, broadcasts.AllowOnOtherSitesTries);
        Assert.HasCount(AppConsts.EmbedTries + 3, hub.OnAir);
    }

    [TestMethod]
    public async Task TheNextBroadcastIsToldAndAllowedOnOtherSitesAgain()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, Second);
        await announcer.CloseAsync(CancellationToken.None);
        await FollowAsync(announcer, Broadcast, Second);

        Assert.HasCount(2, hub.OnAir);
        Assert.HasCount(2, broadcasts.AllowedOnOtherSites);
    }

    [TestMethod]
    public async Task TheSiteIsToldAgainAtEveryReportWhileTheBroadcastLasts()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval + AppConsts.OnAirReportInterval + Second);

        Assert.HasCount(3, hub.OnAir);
    }

    [TestMethod]
    public async Task ABroadcastOnTheAirStaysOnTheAirWhenYouTubeStopsAnswering()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, Second);

        broadcasts.FailsToSayWhetherItIsLive = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval + Second);

        Assert.HasCount(2, hub.OnAir);
    }

    [TestMethod]
    public async Task ABroadcastYouTubeSaysNothingAboutIsNotOnTheAir()
    {
        var announcer = Announcer();

        broadcasts.FailsToSayWhetherItIsLive = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        Assert.IsEmpty(hub.OnAir);
    }

    [TestMethod]
    public async Task ABroadcastWithoutAVideoOfYouTubeIsNotTold()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;

        await FollowAsync(announcer, WithoutVideo, AppConsts.OnAirReportInterval);

        Assert.IsEmpty(hub.OnAir);
    }

    [TestMethod]
    public async Task ClosingTellsTheSiteTheBroadcastLeftTheAir()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, Second);
        await announcer.CloseAsync(CancellationToken.None);

        Assert.AreEqual(1, hub.OffAir);
    }

    [TestMethod]
    public async Task ClosingABroadcastThatNeverWentOnTheAirTellsNothing()
    {
        var announcer = Announcer();

        await FollowAsync(announcer, Broadcast, Second);
        await announcer.CloseAsync(CancellationToken.None);

        Assert.AreEqual(0, hub.OffAir);
    }

    [TestMethod]
    public async Task TheNextBroadcastIsAskedAboutAgain()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;

        await FollowAsync(announcer, Broadcast, Second);
        await announcer.CloseAsync(CancellationToken.None);

        broadcasts.IsLive = false;

        await FollowAsync(announcer, Broadcast, Second);

        Assert.HasCount(1, hub.OnAir);
    }

    [TestMethod]
    public async Task TheSiteIsToldWhereTheVideoIsAtAMomentOfTheMatch()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.StartedAt = Clock.Start + Second * 72;
        publisher.Opening = Opening(Clock.Start, 60);

        await FollowAsync(announcer, Broadcast, Second);

        publisher.Opening = new StreamOpening
        {
            CapturedAt = Clock.Start + Second * 600,
            StreamStartedAt = Clock.Start + Second * 60,
            SentBefore = Second * 585
        };

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        Assert.HasCount(2, hub.OnAir);
        Assert.AreEqual(Clock.Start, hub.OnAir[0].CapturedAt);
        Assert.AreEqual(-12, hub.OnAir[0].PositionInSeconds);
        Assert.AreEqual(Clock.Start + Second * 600, hub.OnAir[1].CapturedAt);
        Assert.AreEqual(573, hub.OnAir[1].PositionInSeconds);
        Assert.AreEqual(1, broadcasts.StatusReads);
    }

    [TestMethod]
    public async Task WithoutTheStartOfTheVideoTheSiteIsStillToldAndYouTubeIsAskedAgain()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        publisher.Opening = Opening(Clock.Start, 60);

        await FollowAsync(announcer, Broadcast, Second);

        broadcasts.StartedAt = Clock.Start + Second * 50;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirReportInterval);

        Assert.HasCount(2, hub.OnAir);
        Assert.IsNull(hub.OnAir[0].CapturedAt);
        Assert.IsNull(hub.OnAir[0].PositionInSeconds);
        Assert.AreEqual(10, hub.OnAir[1].PositionInSeconds);
    }

    [TestMethod]
    public async Task TheStartOfTheVideoIsAskedAgainForTheNextBroadcast()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.StartedAt = Clock.Start;
        publisher.Opening = Opening(Clock.Start, 60);

        await FollowAsync(announcer, Broadcast, Second);
        await announcer.CloseAsync(CancellationToken.None);

        broadcasts.StartedAt = Clock.Start + Second * 40;

        await FollowAsync(announcer, Broadcast, Second);

        Assert.AreEqual(60, hub.OnAir[0].PositionInSeconds);
        Assert.AreEqual(20, hub.OnAir[1].PositionInSeconds);
    }

    [TestMethod]
    public async Task ABroadcastOnTheAirIsAskedAboutAgainOnceAMinute()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.StartedAt = Clock.Start;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirStatusInterval * 3);

        Assert.AreEqual(3, broadcasts.StatusReads);
        Assert.IsFalse(announcer.IsOver);
    }

    [TestMethod]
    public async Task ABroadcastYouTubeEndedByItselfIsOver()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.StartedAt = Clock.Start;

        await FollowAsync(announcer, Broadcast, Second);

        broadcasts.EndedByYouTube = Broadcast.Id;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirStatusInterval - Second);

        var beforeTheNextQuestion = announcer.IsOver;

        await FollowAsync(announcer, Broadcast, Second);

        Assert.IsFalse(beforeTheNextQuestion);
        Assert.IsTrue(announcer.IsOver);
    }

    [TestMethod]
    public async Task ABroadcastOnTheAirIsNotOverWhenYouTubeStopsAnswering()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.StartedAt = Clock.Start;

        await FollowAsync(announcer, Broadcast, Second);

        broadcasts.FailsToSayWhetherItIsLive = true;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirStatusInterval * 3);

        Assert.IsFalse(announcer.IsOver);
    }

    [TestMethod]
    public async Task TheNextBroadcastIsNotOverBecauseTheLastOneWas()
    {
        var announcer = Announcer();

        broadcasts.EndedByYouTube = Broadcast.Id;

        await FollowAsync(announcer, Broadcast, Second);

        var wasOver = announcer.IsOver;

        await announcer.CloseAsync(CancellationToken.None);

        Assert.IsTrue(wasOver);
        Assert.IsFalse(announcer.IsOver);
    }

    [TestMethod]
    public async Task TheStartOfTheVideoIsKeptWhenYouTubeStopsSayingIt()
    {
        var announcer = Announcer();

        broadcasts.IsLive = true;
        broadcasts.StartedAt = Clock.Start + Second * 50;
        publisher.Opening = Opening(Clock.Start, 60);

        await FollowAsync(announcer, Broadcast, Second);

        broadcasts.StartedAt = null;

        await FollowAsync(announcer, Broadcast, AppConsts.OnAirStatusInterval);

        var last = hub.OnAir.Last();

        Assert.AreEqual(2, broadcasts.StatusReads);
        Assert.AreEqual(10, last.PositionInSeconds);
    }

    private static StreamOpening Opening(DateTimeOffset capturedAt, int secondsLater)
    {
        return new StreamOpening
        {
            CapturedAt = capturedAt,
            StreamStartedAt = capturedAt + Second * secondsLater,
            SentBefore = TimeSpan.Zero
        };
    }

    private BroadcastAnnouncer Announcer()
    {
        return new BroadcastAnnouncer(hub, broadcasts, publisher, time, NullLogger<BroadcastAnnouncer>.Instance);
    }

    private async Task FollowAsync(BroadcastAnnouncer announcer, Broadcast broadcast, TimeSpan duration)
    {
        var seconds = (int)(duration / Second);

        for (var second = 0; second < seconds; second++)
        {
            await announcer.FollowAsync(broadcast, CancellationToken.None);

            time.Advance(Second);
        }
    }
}
