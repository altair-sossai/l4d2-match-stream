using L4D2MatchStream.Sessions;
using L4D2MatchStream.Sessions.Enums;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Sessions;

[TestClass]
public class StreamWorkerTests
{
    private const int Attempts = 2;

    [TestMethod]
    public async Task ABroadcastThatYouTubeRefusesToCreateIsTriedAgain()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.FailsToStart = true;
        scenario.MatchStarts();

        await scenario.RunAsync(Clock.Second);

        scenario.Game.IsConnected = true;

        var worker = new StreamWorker(scenario.Director, scenario.Time, NullLogger<StreamWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);

        await Clock.AdvanceUntilAsync(scenario.Time, () => scenario.Broadcasts.Titles.Count >= Attempts);

        await worker.StopAsync(CancellationToken.None);

        Assert.HasCount(Attempts, scenario.Broadcasts.Titles);
    }

    [TestMethod]
    public async Task StoppingTheServiceClosesWhatIsOpenAndEndsTheBroadcastOnAir()
    {
        var scenario = new DirectorScenario();

        await scenario.GoLiveAsync();

        var worker = new StreamWorker(scenario.Director, scenario.Time, NullLogger<StreamWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        Assert.AreEqual(SessionState.Idle, scenario.Director.State);
        Assert.IsFalse(scenario.Game.IsRunning);
        Assert.IsFalse(scenario.Encoder.Capturing);
        Assert.IsTrue(scenario.Publisher.IsStopped);
        Assert.AreEqual(1, scenario.Broadcasts.Ended);
    }
}
