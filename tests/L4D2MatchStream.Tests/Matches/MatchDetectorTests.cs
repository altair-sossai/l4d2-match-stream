using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Matches;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Matches;

[TestClass]
public class MatchDetectorTests
{
    private static readonly DateTimeOffset Start = Clock.Start;

    private static readonly BroadcastPlan Plan = Plans.Detecting(true, 6, 30, 300);
    private static readonly BroadcastPlan TurnedOff = Plans.Detecting(false, 6, 30, 300);

    [TestMethod]
    public void AServerWithEnoughPlayersIsAMatchAfterTheWait()
    {
        var detector = new MatchDetector();
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(Plan, live, Start);
        Assert.IsFalse(detector.IsActive);

        detector.Observe(Plan, live, Start.AddSeconds(29));
        Assert.IsFalse(detector.IsActive);

        detector.Observe(Plan, live, Start.AddSeconds(30));
        Assert.IsTrue(detector.IsActive);
    }

    [TestMethod]
    public void PlayersWhoLeaveBeforeTheWaitAreNotAMatch()
    {
        var detector = new MatchDetector();

        detector.Observe(Plan, Servers.Live(8, 0, ServerState.Online), Start);
        detector.Observe(Plan, Servers.Live(2, 0, ServerState.Online), Start.AddSeconds(20));
        detector.Observe(Plan, Servers.Live(8, 0, ServerState.Online), Start.AddSeconds(40));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void BotsDoNotCountAsPlayers()
    {
        var detector = new MatchDetector();
        var live = Servers.Live(5, 3, ServerState.Online);

        detector.Observe(Plan, live, Start);
        detector.Observe(Plan, live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AServerThatHasNotLoadedItsMatchModeHasNoMatch()
    {
        var detector = new MatchDetector();
        var live = Servers.LiveWithoutMatchMode(8);

        detector.Observe(Plan, live, Start);
        detector.Observe(Plan, live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AnOfflineServerHasNoMatch()
    {
        var detector = new MatchDetector();
        var live = Servers.Live(8, 0, ServerState.Offline);

        detector.Observe(Plan, live, Start);
        detector.Observe(Plan, live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AMatchGoesOnWhenThePlayersComeBackInTime()
    {
        var detector = ActiveDetector();

        detector.Observe(Plan, Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(10));
        detector.Observe(Plan, Servers.Live(8, 0, ServerState.Online), Start.AddMinutes(14));
        detector.Observe(Plan, Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(16));

        Assert.IsTrue(detector.IsActive);
    }

    [TestMethod]
    public void AMatchEndsWhenThePlayersStayAway()
    {
        var detector = ActiveDetector();

        detector.Observe(Plan, Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(10));
        detector.Observe(Plan, Servers.Live(3, 0, ServerState.Online), Start.AddMinutes(15));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AMatchEndsWhenTheSiteStopsAnsweringForTooLong()
    {
        var detector = ActiveDetector();

        detector.Observe(Plan, null, Start.AddMinutes(10));
        Assert.IsTrue(detector.IsActive);

        detector.Observe(Plan, null, Start.AddMinutes(15));
        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void ABroadcastTurnedOffOnTheSiteHasNoMatch()
    {
        var detector = new MatchDetector();
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(TurnedOff, live, Start);
        detector.Observe(TurnedOff, live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AMatchEndsAfterTheWaitWhenTheBroadcastIsTurnedOffOnTheSite()
    {
        var detector = ActiveDetector();
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(TurnedOff, live, Start.AddMinutes(10));
        Assert.IsTrue(detector.IsActive);

        detector.Observe(TurnedOff, live, Start.AddMinutes(15));
        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void WithoutAPlanThereIsNoMatch()
    {
        var detector = new MatchDetector();
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(null, live, Start);
        detector.Observe(null, live, Start.AddMinutes(1));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void AMatchEndsAtOnceWhenThereIsNoPlanAnymore()
    {
        var detector = ActiveDetector();

        detector.Observe(null, Servers.Live(8, 0, ServerState.Online), Start.AddMinutes(10));

        Assert.IsFalse(detector.IsActive);
    }

    [TestMethod]
    public void ThePlayersNeededAndTheWaitsAreTheOnesOfThePlan()
    {
        var detector = new MatchDetector();
        var plan = Plans.Detecting(true, 2, 5, 10);
        var playing = Servers.Live(2, 0, ServerState.Online);
        var alone = Servers.Live(1, 0, ServerState.Online);

        detector.Observe(plan, playing, Start);
        detector.Observe(plan, playing, Start.AddSeconds(4));
        Assert.IsFalse(detector.IsActive);

        detector.Observe(plan, playing, Start.AddSeconds(5));
        Assert.IsTrue(detector.IsActive);

        detector.Observe(plan, alone, Start.AddSeconds(20));
        detector.Observe(plan, alone, Start.AddSeconds(29));
        Assert.IsTrue(detector.IsActive);

        detector.Observe(plan, alone, Start.AddSeconds(30));
        Assert.IsFalse(detector.IsActive);
    }

    private static MatchDetector ActiveDetector()
    {
        var detector = new MatchDetector();
        var live = Servers.Live(8, 0, ServerState.Online);

        detector.Observe(Plan, live, Start);
        detector.Observe(Plan, live, Start.AddSeconds(30));

        return detector;
    }
}
