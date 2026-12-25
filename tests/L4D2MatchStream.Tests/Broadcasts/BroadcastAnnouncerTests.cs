using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Models;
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

        Assert.AreEqual("broadcast-1", hub.OnAir.Single());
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

        Assert.AreEqual("broadcast-1", hub.OnAir.Single());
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

    private BroadcastAnnouncer Announcer()
    {
        return new BroadcastAnnouncer(hub, broadcasts, time, NullLogger<BroadcastAnnouncer>.Instance);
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
