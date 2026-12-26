using L4D2MatchStream.Game;
using L4D2MatchStream.Game.Enums;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Game;

[TestClass]
public class GameClientTests
{
    private const string OnTheServer = "hostname: Competitive 1\nmap     : c2m1_highway\n";
    private const string NoPosition = "setpos 0.000000 0.000000 0.000000;setang 0.000000 0.000000 0.000000\n";
    private const string Position = "setpos 10715.875000 7907.875000 -480.500000;setang 0.000000 160.499268 0.000000\n";
    private const string NotConnected = "Not connected to server.\n" + NoPosition;
    private const string PositionWhileLoading = "setpos 10728.000000 7836.000000 -527.487305;setang 0.000000 0.000000 0.000000\n";
    private const string Name = "\"name\" = \"Broadcast - Server 1\" ( def. \"unnamed\" )\n";
    private const string OtherPlayerLoading = "# 4 1 \"Someone\" STEAM_1:0:1 00:05 40 0 spawning 100000\n";
    private const string OwnPlayerLoading = "# 10 2 \"Broadcast - Server 1\" STEAM_1:1:2 00:03 33 0 spawning 100000\n";
    private const string OwnPlayerActive = "# 10 2 \"Broadcast - Server 1\" STEAM_1:1:2 04:31 33 0 active 100000\n";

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

    [TestMethod]
    public async Task AGameSentBackIntoTheServerIsLoadingWhileItKeepsItsLastPosition()
    {
        using var console = new FakeGameConsole(OnTheServer + OwnPlayerLoading + Position + Name);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, state);
    }

    [TestMethod]
    public async Task AGameWhoseOwnPlayerIsActiveIsPlayingWhileAnotherPlayerLoads()
    {
        using var console = new FakeGameConsole(OnTheServer + OtherPlayerLoading + OwnPlayerActive + Position + Name);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, state);
    }

    [TestMethod]
    public async Task AGameThatIsNotOnTheListOfPlayersGoesByItsPosition()
    {
        using var console = new FakeGameConsole(OnTheServer + OtherPlayerLoading + Position + Name);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, state);
    }

    [TestMethod]
    public async Task AGameSentBackIntoTheServerIsLoadingUntilItsPositionChanges()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerLoading + PositionWhileLoading + Name,
            OnTheServer + OwnPlayerActive + PositionWhileLoading + Name,
            OnTheServer + OwnPlayerActive + Position + Name,
            OnTheServer + OwnPlayerActive + Position + Name);

        var client = Client(console, TimeProvider.System);

        var loading = await client.StateAsync(CancellationToken.None);
        var active = await client.StateAsync(CancellationToken.None);
        var moved = await client.StateAsync(CancellationToken.None);
        var still = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, loading);
        Assert.AreEqual(GameState.Loading, active);
        Assert.AreEqual(GameState.Playing, moved);
        Assert.AreEqual(GameState.Playing, still);
    }

    [TestMethod]
    public async Task AGameThatKeepsThePositionItLoadedWithIsPlayingAfterAWhile()
    {
        var time = new FakeTimeProvider(Clock.Start);

        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerLoading + PositionWhileLoading + Name,
            OnTheServer + OwnPlayerActive + PositionWhileLoading + Name,
            OnTheServer + OwnPlayerActive + PositionWhileLoading + Name,
            OnTheServer + OwnPlayerActive + PositionWhileLoading + Name);

        var client = Client(console, time);

        await client.StateAsync(CancellationToken.None);

        var active = await client.StateAsync(CancellationToken.None);

        time.Advance(AppConsts.GameShowTimeout);

        var late = await client.StateAsync(CancellationToken.None);
        var still = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, active);
        Assert.AreEqual(GameState.Playing, late);
        Assert.AreEqual(GameState.Playing, still);
    }

    [TestMethod]
    public async Task AGameThatLoadsAgainWaitsForItsPositionToChangeAgain()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + Position + Name,
            OnTheServer + OwnPlayerLoading + Position + Name,
            OnTheServer + OwnPlayerActive + Position + Name,
            OnTheServer + OwnPlayerActive + PositionWhileLoading + Name);

        var client = Client(console, TimeProvider.System);

        var playing = await client.StateAsync(CancellationToken.None);
        var loading = await client.StateAsync(CancellationToken.None);
        var active = await client.StateAsync(CancellationToken.None);
        var moved = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, playing);
        Assert.AreEqual(GameState.Loading, loading);
        Assert.AreEqual(GameState.Loading, active);
        Assert.AreEqual(GameState.Playing, moved);
    }

    private static GameClient Client(FakeGameConsole console)
    {
        return Client(console, TimeProvider.System);
    }

    private static GameClient Client(FakeGameConsole console, TimeProvider time)
    {
        var settings = new GameSettings
        {
            ConsolePort = console.Port
        };

        return new GameClient(settings, time, NullLogger<GameClient>.Instance);
    }
}
