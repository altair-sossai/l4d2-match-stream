using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Sessions.Enums;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Sessions;

[TestClass]
public class StreamDirectorTests
{
    private static readonly TimeSpan Second = Clock.Second;
    private static readonly string[] StartCommands = ["-score", "mat_setvideomode {width} {height} 0"];

    [TestMethod]
    public async Task NothingStartsWithoutAMatch()
    {
        var scenario = new DirectorScenario();

        scenario.MatchEnds();

        await scenario.RunAsync(TimeSpan.FromMinutes(1));

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsEmpty(scenario.Game.Starts);
        Assert.IsEmpty(scenario.Broadcasts.Titles);
    }

    [TestMethod]
    public async Task AMatchStartsTheGameOnTheAddressOfTheServer()
    {
        var scenario = new DirectorScenario();

        scenario.MatchStarts();

        await scenario.RunAsync(Second);

        Assert.AreEqual(SessionState.Starting, scenario.Director.State);
        Assert.AreEqual(Servers.Address, scenario.Game.Starts.Single());
    }

    [TestMethod]
    [DataRow("203.0.113.10:27015;quit")]
    [DataRow("203.0.113.10:27015\nquit")]
    [DataRow("203.0.113.10:27015\n")]
    [DataRow("203.0.113.10:27015 +quit")]
    [DataRow("203.0.113.10:27015\"")]
    [DataRow("203.0.113.10")]
    [DataRow("-novid:27015")]
    [DataRow("")]
    public async Task AnAddressThatIsNotAHostAndAPortNeverReachesTheGame(string address)
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Live = Servers.LiveOf(Servers.Name, address);

        await scenario.RunAsync(TimeSpan.FromMinutes(1));

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsEmpty(scenario.Game.Starts);
    }

    [TestMethod]
    public async Task AnAddressWithAHostNameStartsTheGame()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Live = Servers.LiveOf(Servers.Name, "play.example.com:27015");

        await scenario.RunAsync(Second);

        CollectionAssert.AreEqual(new[] { "play.example.com:27015" }, scenario.Game.Starts);
    }

    [TestMethod]
    public async Task TheBroadcastWaitsForTheGameToJoinTheServer()
    {
        var scenario = new DirectorScenario();

        scenario.MatchStarts();

        await scenario.RunAsync(TimeSpan.FromMinutes(1));

        Assert.AreEqual(SessionState.Starting, scenario.Director.State);
        Assert.IsEmpty(scenario.Broadcasts.Titles);
        Assert.AreEqual(0, scenario.Encoder.Starts);
    }

    [TestMethod]
    public async Task TheBroadcastWaitsForTheGameToFinishLoadingTheMap()
    {
        var scenario = new DirectorScenario();

        scenario.Game.IsLoading = true;

        await scenario.GoLiveAsync();

        Assert.AreEqual(SessionState.Starting, scenario.Director.State);
        Assert.IsEmpty(scenario.Broadcasts.Titles);
        Assert.IsEmpty(scenario.Game.Commands);

        scenario.Game.IsLoading = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
    }

    [TestMethod]
    public async Task TheBroadcastStartsWhenTheGameJoinsTheServer()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.AreEqual(FakeBroadcastService.IngestUrl, scenario.Publisher.IngestUrl);
        Assert.AreEqual(1, scenario.Encoder.Starts);
    }

    [TestMethod]
    public async Task TheTitleHasTheCampaignAndTheServer()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        var title = scenario.Broadcasts.Titles.Single();

        Assert.AreEqual(Servers.Campaign + " | " + Servers.Name, title);
    }

    [TestMethod]
    public async Task TheTitleFollowsTheTemplateOfThePlan()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Of("{server} - {campaign}", BroadcastPrivacy.Public, 60);

        await scenario.GoLiveAsync();

        var title = scenario.Broadcasts.Titles.Single();

        Assert.AreEqual(Servers.Name + " - " + Servers.Campaign, title);
    }

    [TestMethod]
    public async Task TheBroadcastIsCreatedWithThePrivacyAndTheServerOfThePlan()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Of(Plans.Title, BroadcastPrivacy.Unlisted, 60);

        await scenario.GoLiveAsync();

        var started = scenario.Broadcasts.Started.Single();

        Assert.AreEqual(BroadcastPrivacy.Unlisted, started.Privacy);
        Assert.AreEqual(Plans.Server, started.Server);
    }

    [TestMethod]
    [DataRow(60, 60)]
    [DataRow(300, 300)]
    [DataRow(5, 60)]
    [DataRow(100000, 900)]
    public async Task TheBroadcastIsAsLateAsThePlanSaysWithinTheLimits(int asked, int expected)
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Of(Plans.Title, BroadcastPrivacy.Public, asked);

        await scenario.GoLiveAsync();

        Assert.AreEqual(TimeSpan.FromSeconds(expected), scenario.Publisher.Delay);
    }

    [TestMethod]
    public async Task NothingStartsWhileTheSiteGivesNoPlan()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = null;
        scenario.MatchStarts();

        await scenario.RunAsync(TimeSpan.FromMinutes(1));

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsEmpty(scenario.Game.Starts);
        Assert.IsEmpty(scenario.Hub.LiveAsked);
    }

    [TestMethod]
    public async Task APlanThatArrivesLaterStartsTheMatchThatIsOn()
    {
        var scenario = new DirectorScenario();
        var plan = scenario.Hub.Plan;

        scenario.Hub.Plan = null;
        scenario.MatchStarts();

        await scenario.RunAsync(Second + Second + Second);

        scenario.Hub.Plan = plan;

        await scenario.RunAsync(Second);

        Assert.AreEqual(4, scenario.Hub.PlanReads);
        Assert.AreEqual(SessionState.Starting, scenario.Director.State);
    }

    [TestMethod]
    public async Task ThePlanIsAskedAgainOnlyAfterItsInterval()
    {
        var scenario = new DirectorScenario();

        await scenario.RunAsync(DirectorScenario.SettingsInterval);

        Assert.AreEqual(1, scenario.Hub.PlanReads);

        await scenario.RunAsync(Second);

        Assert.AreEqual(2, scenario.Hub.PlanReads);
    }

    [TestMethod]
    public async Task TheServerAskedAboutIsTheOneOfThePlan()
    {
        var scenario = new DirectorScenario();

        await scenario.RunAsync(Second + Second);

        CollectionAssert.AreEqual(new[] { Plans.Server, Plans.Server }, scenario.Hub.LiveAsked);
    }

    [TestMethod]
    public async Task APlanThatCannotBeReadKeepsTheLastOne()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Hub.Plan = null;

        await scenario.RunAsync(DirectorScenario.SettingsInterval + DirectorScenario.SettingsInterval);

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
    }

    [TestMethod]
    public async Task ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Hub.Plan = Plans.Detecting(false, 6, 0, 0);

        await scenario.RunAsync(DirectorScenario.SettingsInterval + Second);

        Assert.AreEqual(SessionState.Draining, scenario.Director.State);
    }

    [TestMethod]
    public async Task TheScoreOfTheLastMapIsOnTheBroadcastBeforeItEnds()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Hub.Matches.Add(Games.Of(7, Servers.Campaign, 812, 640, scenario.Time.GetUtcNow()));
        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second);

        scenario.Publisher.IsDrained = true;

        await scenario.RunAsync(Second);

        Assert.AreEqual("Dark Carnival 812 x 640 | Competitive 1", scenario.Broadcasts.Updates.Single().Title);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
    }

    [TestMethod]
    public async Task TheTitleFitsWhatYouTubeTakes()
    {
        var scenario = new DirectorScenario();
        var name = "<b>" + new string((char)65, 200) + "</b>";

        scenario.Hub.Live = Servers.LiveOf(name, Servers.Address);

        await scenario.RunAsync(Second);

        scenario.Game.IsConnected = true;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        var title = scenario.Broadcasts.Titles.Single();

        Assert.AreEqual(100, title.Length);
        Assert.DoesNotContain("<", title);
        Assert.DoesNotContain(">", title);
    }

    [TestMethod]
    public async Task TheConnectedCommandsAreSentAgainAtEveryCheckWhileTheGameIsOnTheServer()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        CollectionAssert.AreEqual(DirectorScenario.ConnectedCommands, scenario.Game.Commands);
    }

    [TestMethod]
    public async Task TheStartCommandsAreSentBeforeTheConnectedCommandsWithThePictureOfTheBroadcast()
    {
        var scenario = new DirectorScenario(StartCommands);

        await scenario.GoLiveAsync();

        string[] expected = ["-score", "mat_setvideomode 1280 720 0", .. DirectorScenario.ConnectedCommands];
        var first = scenario.Game.Commands.Take(expected.Length).ToArray();

        CollectionAssert.AreEqual(expected, first);
    }

    [TestMethod]
    public async Task TheStartCommandsAreSentOnlyOnceWhileTheSameGameIsOpen()
    {
        var scenario = new DirectorScenario(StartCommands);

        await scenario.GoLiveAsync();

        scenario.Game.IsLoading = true;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        scenario.Game.IsLoading = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        var sent = scenario.Game.Commands.Count(command => command == "-score");

        Assert.AreEqual(1, sent);
    }

    [TestMethod]
    public async Task TheStartCommandsAreSentAgainToAGameThatWasStartedAgain()
    {
        var scenario = new DirectorScenario(StartCommands);

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsRunning = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.IsEmpty(scenario.Game.Commands);

        scenario.Game.IsConnected = true;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        string[] expected = ["-score", "mat_setvideomode 1280 720 0", .. DirectorScenario.ConnectedCommands];

        CollectionAssert.AreEqual(expected, scenario.Game.Commands);
    }

    [TestMethod]
    public async Task TheConnectedCommandsAreSentBeforeTheCaptureStarts()
    {
        var scenario = new DirectorScenario();

        scenario.Encoder.FailsToStart = true;

        await Assert.ThrowsExactlyAsync<IOException>(scenario.GoLiveAsync);

        CollectionAssert.AreEqual(DirectorScenario.ConnectedCommands, scenario.Game.Commands);
    }

    [TestMethod]
    public async Task AGameThatNeverJoinsIsStartedAgain()
    {
        var scenario = new DirectorScenario();

        scenario.MatchStarts();

        await scenario.RunAsync(DirectorScenario.StartTimeout + DirectorScenario.CheckInterval + Second + Second);

        Assert.AreEqual(1, scenario.Game.Stops);
        Assert.HasCount(2, scenario.Game.Starts);
        Assert.AreEqual(SessionState.Starting, scenario.Director.State);
    }

    [TestMethod]
    public async Task AMatchThatEndsBeforeTheGameJoinsClosesTheGame()
    {
        var scenario = new DirectorScenario();

        scenario.MatchStarts();

        await scenario.RunAsync(Second);

        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsFalse(scenario.Game.IsRunning);
    }

    [TestMethod]
    public async Task AGameThatLeavesTheServerHasOneCheckToComeBackByItself()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsConnected = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.IsEmpty(scenario.Game.Commands);
    }

    [TestMethod]
    public async Task AGameThatLoadsAnotherMapIsNotToldToJoinAgain()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsLoading = true;

        await scenario.RunAsync(DirectorScenario.JoinTimeout + DirectorScenario.JoinTimeout);

        Assert.IsEmpty(scenario.Game.Commands);
        Assert.HasCount(1, scenario.Game.Starts);
    }

    [TestMethod]
    public async Task TheConnectedCommandsAreSentAgainWhenAnotherMapFinishesLoading()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsLoading = true;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        scenario.Game.IsLoading = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        CollectionAssert.AreEqual(DirectorScenario.ConnectedCommands, scenario.Game.Commands);
    }

    [TestMethod]
    public async Task AGameThatLeavesTheServerAndDoesNotComeBackJoinsItAgain()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsConnected = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + DirectorScenario.CheckInterval + Second);

        Assert.AreEqual("connect " + Servers.Address, scenario.Game.Commands.Single());
    }

    [TestMethod]
    public async Task AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Detecting(true, 1, 0, 300);

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsConnected = false;
        scenario.Hub.Live = Servers.LiveWithoutMatchMode(8);

        await scenario.RunAsync(DirectorScenario.JoinTimeout);

        Assert.IsEmpty(scenario.Game.Commands);

        scenario.MatchStarts();

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.AreEqual("connect " + Servers.Address, scenario.Game.Commands.Single());
    }

    [TestMethod]
    public async Task AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Detecting(true, 1, 0, 300);

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsConnected = false;
        scenario.Hub.Live = null;

        await scenario.RunAsync(DirectorScenario.CheckInterval + DirectorScenario.CheckInterval + Second);

        Assert.AreEqual("connect " + Servers.Address, scenario.Game.Commands.Single());
    }

    [TestMethod]
    public async Task TheGameHasTimeToJoinBeforeAnotherTry()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.Commands.Clear();
        scenario.Game.IsConnected = false;

        await scenario.RunAsync(DirectorScenario.JoinTimeout);

        Assert.HasCount(1, scenario.Game.Commands);

        await scenario.RunAsync(DirectorScenario.CheckInterval + DirectorScenario.CheckInterval);

        Assert.HasCount(2, scenario.Game.Commands);
    }

    [TestMethod]
    public async Task TheConnectedCommandsAreSentAgainAfterJoiningAgain()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.IsConnected = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        scenario.Game.Commands.Clear();
        scenario.Game.IsConnected = true;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        CollectionAssert.AreEqual(DirectorScenario.ConnectedCommands, scenario.Game.Commands);
    }

    [TestMethod]
    public async Task AGameThatClosedIsStartedAgain()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Game.IsRunning = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.HasCount(2, scenario.Game.Starts);
        Assert.AreEqual(SessionState.Live, scenario.Director.State);
    }

    [TestMethod]
    public async Task TheGameAndTheCaptureUseThePictureOfThePlan()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Filming(1920, 1080, 30, 9000);

        await scenario.GoLiveAsync();

        var game = scenario.Game.Videos.Single();
        var capture = scenario.Encoder.Videos.Single();

        Assert.AreEqual(1920, game.Width);
        Assert.AreEqual(1080, game.Height);
        Assert.AreSame(game, capture);
        Assert.AreEqual(30, capture.FramesPerSecond);
        Assert.AreEqual(9000, capture.BitrateInKbps);
    }

    [TestMethod]
    public async Task APlanWithNoPictureUsesTheOneOfTheSettings()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        var capture = scenario.Encoder.Videos.Single();

        Assert.AreEqual(DirectorScenario.Video.Width, capture.Width);
        Assert.AreEqual(DirectorScenario.Video.Height, capture.Height);
        Assert.AreEqual(DirectorScenario.Video.FramesPerSecond, capture.FramesPerSecond);
        Assert.AreEqual(DirectorScenario.Video.BitrateInKbps, capture.BitrateInKbps);
    }

    [TestMethod]
    public async Task APictureChangedOnTheSiteWaitsForTheNextBroadcast()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Filming(1280, 720, 60, 6000);

        await scenario.GoLiveAsync();

        scenario.Hub.Plan = Plans.Filming(1920, 1080, 60, 12000);

        await scenario.RunAsync(DirectorScenario.SettingsInterval);

        scenario.Encoder.Capturing = false;
        scenario.Game.IsRunning = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.IsTrue(scenario.Encoder.Videos.All(video => video.Height == 720));
        Assert.IsTrue(scenario.Game.Videos.All(video => video.Height == 720));
        Assert.HasCount(2, scenario.Encoder.Videos);
        Assert.HasCount(2, scenario.Game.Videos);
    }

    [TestMethod]
    public async Task ACaptureThatStoppedIsStartedAgain()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Encoder.Capturing = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.AreEqual(2, scenario.Encoder.Starts);
    }

    [TestMethod]
    public async Task TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.MatchEnds();

        await scenario.RunAsync(DirectorScenario.Delay);

        Assert.AreEqual(SessionState.Draining, scenario.Director.State);
        Assert.IsFalse(scenario.Game.IsRunning);
        Assert.IsFalse(scenario.Encoder.Capturing);
        Assert.IsTrue(scenario.Publisher.IsComplete);
        Assert.IsFalse(scenario.Publisher.IsStopped);
        Assert.AreEqual(0, scenario.Broadcasts.Ended);

        scenario.Publisher.IsDrained = true;

        await scenario.RunAsync(Second);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsTrue(scenario.Publisher.IsStopped);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
    }

    [TestMethod]
    public async Task TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        var whilePlaying = scenario.Hub.OnAir.Count;

        scenario.MatchEnds();

        await scenario.RunAsync(DirectorScenario.Delay);

        var whileDraining = scenario.Hub.OnAir.Count;

        scenario.Publisher.IsDrained = true;

        await scenario.RunAsync(Second);

        Assert.IsGreaterThan(0, whilePlaying);
        Assert.IsGreaterThan(whilePlaying, whileDraining);
        Assert.AreEqual("broadcast-1", scenario.Hub.OnAir.DistinctBy(report => report.VideoId).Single().VideoId);
        Assert.AreEqual(1, scenario.Hub.OffAir);
    }

    [TestMethod]
    public async Task ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.MatchEnds();

        await scenario.RunAsync(DirectorScenario.Delay + AppConsts.DrainGrace + Second + Second);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsTrue(scenario.Publisher.IsStopped);
    }

    [TestMethod]
    public async Task ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.FailsToEnd = true;
        scenario.Publisher.IsDrained = true;

        await scenario.GoLiveAsync();

        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second + Second);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
    }

    [TestMethod]
    public async Task ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        scenario.Broadcasts.EndedByYouTube = "broadcast-1";

        await scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval + DirectorScenario.CheckInterval);

        var told = scenario.Hub.OnAir.Last();

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(2, scenario.Broadcasts.Titles);
        Assert.HasCount(1, scenario.Game.Starts);
        Assert.AreEqual(2, scenario.Encoder.Starts);
        Assert.IsTrue(scenario.Encoder.Capturing);
        Assert.AreEqual(1, scenario.Hub.OffAir);
        Assert.AreEqual("broadcast-2", told.VideoId);
        Assert.Contains("YouTube ended the broadcast", scenario.Log.Errors.Single());
    }

    [TestMethod]
    public async Task TheBroadcastThatFollowsOneYouTubeEndedWaitsTheWholeDelayAgain()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        scenario.Broadcasts.EndedByYouTube = "broadcast-1";

        await scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval + DirectorScenario.CheckInterval);

        Assert.AreEqual(2, scenario.Publisher.Starts);
        Assert.IsFalse(scenario.Publisher.IsStopped);
        Assert.AreEqual(DirectorScenario.Delay, scenario.Publisher.Delay);
        Assert.AreEqual(FakeBroadcastService.IngestUrl, scenario.Publisher.IngestUrl);
    }

    [TestMethod]
    public async Task AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        for (var number = 1; number <= AppConsts.DefaultBroadcastsPerMatch; number++)
        {
            scenario.Broadcasts.EndedByYouTube = $"broadcast-{number}";

            await scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval + DirectorScenario.CheckInterval);
        }

        await scenario.RunAsync(DirectorScenario.StartTimeout);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.HasCount(AppConsts.DefaultBroadcastsPerMatch, scenario.Broadcasts.Titles);
        Assert.HasCount(1, scenario.Game.Starts);
        Assert.IsFalse(scenario.Game.IsRunning);
        Assert.IsFalse(scenario.Encoder.Capturing);
        Assert.IsTrue(scenario.Publisher.IsStopped);
        Assert.AreEqual(AppConsts.DefaultBroadcastsPerMatch, scenario.Hub.OffAir);
        Assert.HasCount(AppConsts.DefaultBroadcastsPerMatch, scenario.Log.Errors);
        Assert.Contains("The rest of the match is not broadcast.", scenario.Log.Errors.Last());
    }

    [TestMethod]
    public async Task TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        for (var number = 1; number <= AppConsts.DefaultBroadcastsPerMatch; number++)
        {
            scenario.Broadcasts.EndedByYouTube = $"broadcast-{number}";

            await scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval + DirectorScenario.CheckInterval);
        }

        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second + Second);
        await scenario.GoLiveAsync();

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(AppConsts.DefaultBroadcastsPerMatch + 1, scenario.Broadcasts.Titles);
        Assert.HasCount(2, scenario.Game.Starts);
    }

    [TestMethod]
    public async Task TheSiteSaysHowManyBroadcastsAMatchCanHave()
    {
        var scenario = new DirectorScenario();

        scenario.Hub.Plan = Plans.Limited(1);
        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        scenario.Broadcasts.EndedByYouTube = "broadcast-1";

        await scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval + DirectorScenario.CheckInterval);
        await scenario.RunAsync(DirectorScenario.StartTimeout);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.HasCount(1, scenario.Broadcasts.Titles);
        Assert.HasCount(1, scenario.Game.Starts);
        Assert.IsFalse(scenario.Game.IsRunning);
        Assert.HasCount(1, scenario.Log.Errors);
        Assert.Contains("The rest of the match is not broadcast.", scenario.Log.Errors.Last());
    }

    [TestMethod]
    public async Task ABroadcastYouTubeKeepsOnTheAirIsNeverEndedOrFollowedByAnother()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(TimeSpan.FromMinutes(10));

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(1, scenario.Broadcasts.Titles);
        Assert.AreEqual(0, scenario.Broadcasts.Ended);
        Assert.AreEqual(1, scenario.Encoder.Starts);
        Assert.AreEqual(1, scenario.Publisher.Starts);
        Assert.AreEqual(0, scenario.Hub.OffAir);
        Assert.IsEmpty(scenario.Log.Errors);
    }

    [TestMethod]
    public async Task ABroadcastOnTheAirGoesOnWhenYouTubeStopsAnsweringAboutIt()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        scenario.Broadcasts.FailsToSayWhetherItIsLive = true;

        await scenario.RunAsync(TimeSpan.FromMinutes(5));

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(1, scenario.Broadcasts.Titles);
        Assert.AreEqual(0, scenario.Broadcasts.Ended);
        Assert.AreEqual(1, scenario.Publisher.Starts);
    }

    [TestMethod]
    public async Task ABroadcastYouTubeEndedWhileWhatIsLeftIsBeingSentIsNotFollowedByAnother()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second);

        scenario.Broadcasts.EndedByYouTube = "broadcast-1";

        await scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval);

        var whileDraining = scenario.Director.State;

        scenario.Publisher.IsDrained = true;

        await scenario.RunAsync(Second);

        Assert.AreEqual(SessionState.Draining, whileDraining);
        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.HasCount(1, scenario.Broadcasts.Titles);
        Assert.AreEqual(1, scenario.Publisher.Starts);
        Assert.IsEmpty(scenario.Log.Errors);
    }

    [TestMethod]
    public async Task ABroadcastThatYouTubeRefusesAfterItEndedTheLastOneIsAskedForAgainWithNothingRunning()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.IsLive = true;
        scenario.Broadcasts.StartedAt = Clock.Start;

        await scenario.GoLiveAsync();
        await scenario.RunAsync(DirectorScenario.CheckInterval);

        scenario.Broadcasts.EndedByYouTube = "broadcast-1";
        scenario.Broadcasts.FailsToStart = true;

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => scenario.RunAsync(AppConsts.OnAirStatusInterval + DirectorScenario.CheckInterval + DirectorScenario.CheckInterval));

        var whileRefused = scenario.Director.State;
        var capturingWhileRefused = scenario.Encoder.Capturing;
        var sendingWhileRefused = !scenario.Publisher.IsStopped;

        scenario.Broadcasts.FailsToStart = false;

        await scenario.RunAsync(AppConsts.BroadcastRetryInterval + Second);

        Assert.AreEqual(SessionState.Starting, whileRefused);
        Assert.IsFalse(capturingWhileRefused);
        Assert.IsFalse(sendingWhileRefused);
        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(3, scenario.Broadcasts.Titles);
        Assert.HasCount(1, scenario.Game.Starts);
    }

    [TestMethod]
    public async Task ABroadcastThatFailsToStartIsTriedAgainOnlyAfterAPause()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.FailsToStart = true;

        await Assert.ThrowsExactlyAsync<HttpRequestException>(scenario.GoLiveAsync);
        await scenario.RunAsync(AppConsts.BroadcastRetryInterval - DirectorScenario.CheckInterval);

        var attemptsDuringThePause = scenario.Broadcasts.Titles.Count;

        scenario.Broadcasts.FailsToStart = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.AreEqual(1, attemptsDuringThePause);
        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(2, scenario.Broadcasts.Titles);
    }

    [TestMethod]
    public async Task AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused()
    {
        var scenario = new DirectorScenario();
        var untilTheNextAttempt = AppConsts.BroadcastRetryInterval + Second;

        scenario.Broadcasts.FailsToStart = true;

        await Assert.ThrowsExactlyAsync<HttpRequestException>(scenario.GoLiveAsync);
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => scenario.RunAsync(untilTheNextAttempt));
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => scenario.RunAsync(untilTheNextAttempt));
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => scenario.RunAsync(untilTheNextAttempt));

        scenario.Game.IsLoading = true;

        await scenario.RunAsync(untilTheNextAttempt);

        Assert.AreEqual(0, scenario.Game.Stops);
        Assert.HasCount(1, scenario.Game.Starts);
        Assert.AreEqual(SessionState.Starting, scenario.Director.State);
    }

    [TestMethod]
    public async Task ACaptureThatFailsToStartDoesNotCreateAnotherBroadcast()
    {
        var scenario = new DirectorScenario();

        scenario.Encoder.FailsToStart = true;

        await Assert.ThrowsExactlyAsync<IOException>(scenario.GoLiveAsync);

        scenario.Encoder.FailsToStart = false;

        await scenario.RunAsync(DirectorScenario.CheckInterval + Second);

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.HasCount(1, scenario.Broadcasts.Titles);
    }

    [TestMethod]
    public async Task AMatchThatEndsAfterTheCaptureFailedToStartEndsTheBroadcast()
    {
        var scenario = new DirectorScenario();

        scenario.Encoder.FailsToStart = true;

        await Assert.ThrowsExactlyAsync<IOException>(scenario.GoLiveAsync);

        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
        Assert.IsTrue(scenario.Publisher.IsStopped);
    }

    [TestMethod]
    public async Task ANewMatchGetsANewBroadcast()
    {
        var scenario = new DirectorScenario();

        scenario.Publisher.IsDrained = true;

        await scenario.GoLiveAsync();

        scenario.MatchEnds();

        await scenario.RunAsync(Second + Second + Second);
        await scenario.GoLiveAsync();

        Assert.HasCount(2, scenario.Broadcasts.Titles);
        Assert.AreEqual(SessionState.Live, scenario.Director.State);
    }

    [TestMethod]
    public async Task StoppingClosesTheGameTheCaptureAndTheBroadcast()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();
        await scenario.Director.StopAsync(CancellationToken.None);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsFalse(scenario.Game.IsRunning);
        Assert.IsFalse(scenario.Encoder.Capturing);
        Assert.IsTrue(scenario.Publisher.IsStopped);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
    }

    [TestMethod]
    public async Task StoppingEndsTheBroadcastWhenTheCaptureDoesNotStop()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Encoder.FailsToStop = true;

        await Assert.ThrowsExactlyAsync<IOException>(() => scenario.Director.StopAsync(CancellationToken.None));

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
    }

    [TestMethod]
    public async Task AStopThatFailedIsFinishedByTheNextOneWithoutEndingTheBroadcastAgain()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Encoder.FailsToStop = true;

        await Assert.ThrowsExactlyAsync<IOException>(() => scenario.Director.StopAsync(CancellationToken.None));

        scenario.Encoder.FailsToStop = false;

        await scenario.Director.StopAsync(CancellationToken.None);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsFalse(scenario.Game.IsRunning);
        Assert.IsFalse(scenario.Encoder.Capturing);
        Assert.IsTrue(scenario.Publisher.IsStopped);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
    }

    [TestMethod]
    public async Task ABroadcastOnAirIsNotEndedWhenTheCaptureThatStoppedDoesNotClose()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        scenario.Encoder.Capturing = false;
        scenario.Encoder.FailsToStop = true;

        await Assert.ThrowsExactlyAsync<IOException>(() => scenario.RunAsync(DirectorScenario.CheckInterval + Second));

        Assert.AreEqual(SessionState.Live, scenario.Director.State);
        Assert.AreEqual(0, scenario.Broadcasts.Ended);
    }
}
