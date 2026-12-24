using L4D2MatchStream.Sessions;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Sessions;

[TestClass]
public class StreamWorkerTests
{
    private const int Attempts = 2;
    private const int Steps = 2000;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(1);

    [TestMethod]
    public async Task ABroadcastThatYouTubeTakesTooLongToCreateIsTriedAgain()
    {
        var scenario = new DirectorScenario();

        scenario.Broadcasts.TimesOut = true;
        scenario.MatchStarts();

        await scenario.RunAsync(Second);

        scenario.Game.IsConnected = true;

        var worker = new StreamWorker(scenario.Director, scenario.Time, NullLogger<StreamWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);

        for (var step = 0; step < Steps && scenario.Broadcasts.Titles.Count < Attempts; step++)
        {
            scenario.Time.Advance(Second);

            await Task.Delay(Pause);
        }

        await worker.StopAsync(CancellationToken.None);

        Assert.HasCount(Attempts, scenario.Broadcasts.Titles);
    }
}
