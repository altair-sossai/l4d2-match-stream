using L4D2MatchStream.Game;
using L4D2MatchStream.Game.Enums;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Game;

[TestClass]
public class GameClientTests
{
    private const string OnTheServer = "hostname: Competitive 1\nmap     : c2m1_highway\n";
    private const string NoPosition = "setpos 0.000000 0.000000 0.000000;setang 0.000000 0.000000 0.000000\n";
    private const string Position = "setpos 10715.875000 7907.875000 -480.500000;setang 0.000000 160.499268 0.000000\n";
    private const string NotConnected = "Not connected to server.\n" + NoPosition;

    [TestMethod]
    public async Task AGameWithNoConsoleIsOffline()
    {
        var console = new FakeGameConsole(string.Empty);

        console.Dispose();

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Offline, state);
    }

    [TestMethod]
    public async Task AGameThatIsNotOnAServerIsOffline()
    {
        using var console = new FakeGameConsole(NotConnected);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Offline, state);
    }

    [TestMethod]
    public async Task AGameOnTheServerWithNoPositionYetIsLoading()
    {
        using var console = new FakeGameConsole(OnTheServer + NoPosition);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, state);
    }

    [TestMethod]
    public async Task AGameOnTheServerWithAPositionIsPlaying()
    {
        using var console = new FakeGameConsole(OnTheServer + Position);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, state);
    }

    private static GameClient Client(FakeGameConsole console)
    {
        var settings = new GameSettings
        {
            ConsolePort = console.Port
        };

        return new GameClient(settings, TimeProvider.System, NullLogger<GameClient>.Instance);
    }
}
