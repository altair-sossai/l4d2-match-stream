using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Matches;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Matches;

[TestClass]
public class MatchDetectorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

    private static readonly MatchSettings Settings = new()
    {
        MinimumPlayers = 6,
        StartAfter = TimeSpan.FromSeconds(30),
        StopAfter = TimeSpan.FromMinutes(5)
    };

    [TestMethod]
    public void AServerWithEnoughPlayersIsAMatchAfterTheWait()
    {
        var detector = new MatchDetector(Settings);
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(live, Start);
        Assert.IsFalse(detector.IsActive);

        detector.Observe(live, Start.AddSeconds(29));
        Assert.IsFalse(detector.IsActive);

        detector.Observe(live, Start.AddSeconds(30));
        Assert.IsTrue(detector.IsActive);
    }

    [TestMethod]
    public void PlayersWhoLeaveBeforeTheWaitAreNotAMatch()
    {
        var detector = new MatchDetector(Settings);

        detector.Observe(Servers.Live(8, 0, ServerState.Online), Start);
        detector.Observe(Servers.Live(2, 0, ServerState.Online), Start.AddSeconds(20));
        detector.Observe(Servers.Live(8, 0, ServerState.Online), Start.AddSeconds(40));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void BotsDoNotCountAsPlayers()
    {
        var detector = new MatchDetector(Settings);
        var live = Servers.Live(5, 3, ServerState.Online);

        detector.Observe(live, Start);
        detector.Observe(live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AnOfflineServerHasNoMatch()
    {
        var detector = new MatchDetector(Settings);
        var live = Servers.Live(8, 0, ServerState.Offline);

        detector.Observe(live, Start);
        detector.Observe(live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AMatchGoesOnWhenThePlayersComeBackInTime()
    {
        var detector = ActiveDetector();

        detector.Observe(Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(10));
        detector.Observe(Servers.Live(8, 0, ServerState.Online), Start.AddMinutes(14));
        detector.Observe(Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(16));

        Assert.IsTrue(detector.IsActive);
    }

    [TestMethod]
    public void AMatchEndsWhenThePlayersStayAway()
    {
        var detector = ActiveDetector();

        detector.Observe(Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(10));
        detector.Observe(Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(15));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AMatchEndsWhenTheSiteStopsAnsweringForTooLong()
    {
        var detector = ActiveDetector();

        detector.Observe(null, Start.AddMinutes(10));
        Assert.IsTrue(detector.IsActive);

        detector.Observe(null, Start.AddMinutes(15));
        Assert.IsFalse(detector.IsActive);
    }

    private static MatchDetector ActiveDetector()
    {
        var detector = new MatchDetector(Settings);
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(live, Start);
        detector.Observe(live, Start.AddSeconds(30));

        return detector;
    }
}
