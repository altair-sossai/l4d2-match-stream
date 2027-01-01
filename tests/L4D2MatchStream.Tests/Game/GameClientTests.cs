using L4D2MatchStream.Capture;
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
    private const string PositionOnEntry = "setpos 10728.000000 7836.000000 -527.487305;setang 0.000000 0.000000 0.000000\n";
    private const string Name = "\"name\" = \"Broadcast - Server 1\" ( def. \"unnamed\" )\n";
    private const string OtherPlayerLoading = "# 4 1 \"Someone\" STEAM_1:0:1 00:05 40 0 spawning 100000\n";
    private const string OwnPlayerLoading = "# 10 2 \"Broadcast - Server 1\" STEAM_1:1:2 00:03 33 0 spawning 100000\n";
    private const string OwnPlayerBackActive = "# 12 2 \"Broadcast - Server 1\" STEAM_1:1:2 00:02 33 0 active 100000\n";
    private const string OwnPlayerActive = "# 10 2 \"Broadcast - Server 1\" STEAM_1:1:2 04:31 33 0 active 100000\n";
    private const string ChatStart = "Someone :  ";
    private const string Address = "203.0.113.5:27015";
    private const string SettingVariable = "Stream__Hub__Key";
    private const string Secret = "the-key-of-the-site";
    private const string OtherVariable = "L4D2_MATCH_STREAM_TEST";
    private const string Kept = "kept";
    private const string AllWritten = "the-game-wrote-them-all";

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
    public async Task AGameOnTheServerIsPlayingWhenItsPositionChanges()
    {
        using var console = new FakeGameConsole(OnTheServer + PositionOnEntry, OnTheServer + Position, OnTheServer + Position);

        var client = Client(console);

        var entered = await client.StateAsync(CancellationToken.None);
        var moved = await client.StateAsync(CancellationToken.None);
        var still = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, entered);
        Assert.AreEqual(GameState.Playing, moved);
        Assert.AreEqual(GameState.Playing, still);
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
        using var console = new FakeGameConsole(
            OnTheServer + OtherPlayerLoading + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OtherPlayerLoading + OwnPlayerActive + Position + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);

        var state = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, state);
    }

    [TestMethod]
    public async Task AGameThatIsNotOnTheListOfPlayersGoesByItsPosition()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OtherPlayerLoading + PositionOnEntry + Name,
            OnTheServer + OtherPlayerLoading + Position + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);

        var state = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, state);
    }

    [TestMethod]
    public async Task AGameSeenActiveForTheFirstTimeIsLoadingWhateverItsPositionWas()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + NoPosition + Name,
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + Position + Name);

        var client = Client(console);

        var withNoPosition = await client.StateAsync(CancellationToken.None);
        var entered = await client.StateAsync(CancellationToken.None);
        var waiting = await client.StateAsync(CancellationToken.None);
        var moved = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, withNoPosition);
        Assert.AreEqual(GameState.Loading, entered);
        Assert.AreEqual(GameState.Loading, waiting);
        Assert.AreEqual(GameState.Playing, moved);
    }

    [TestMethod]
    public async Task AGameThatKeepsThePositionItCameInWithIsPlayingAfterAWhile()
    {
        var time = new FakeTimeProvider(Clock.Start);

        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name);

        var client = Client(console, time);

        await client.StateAsync(CancellationToken.None);

        var waiting = await client.StateAsync(CancellationToken.None);

        time.Advance(AppConsts.GameDrawTimeout);

        var late = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, waiting);
        Assert.AreEqual(GameState.Playing, late);
    }

    [TestMethod]
    public async Task AGameThatLoadsAgainWaitsForItsPositionToChangeAgain()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + Position + Name,
            OnTheServer + OwnPlayerLoading + Position + Name,
            OnTheServer + OwnPlayerActive + Position + Name,
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);

        var playing = await client.StateAsync(CancellationToken.None);
        var loading = await client.StateAsync(CancellationToken.None);
        var entered = await client.StateAsync(CancellationToken.None);
        var moved = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, playing);
        Assert.AreEqual(GameState.Loading, loading);
        Assert.AreEqual(GameState.Loading, entered);
        Assert.AreEqual(GameState.Playing, moved);
    }

    [TestMethod]
    public async Task AGameThatCameBackBetweenTwoChecksWaitsForItsPositionToChangeAgain()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerBackActive + Position + Name,
            OnTheServer + OwnPlayerBackActive + Position + Name,
            OnTheServer + OwnPlayerBackActive + PositionOnEntry + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);

        var back = await client.StateAsync(CancellationToken.None);
        var waiting = await client.StateAsync(CancellationToken.None);
        var moved = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, back);
        Assert.AreEqual(GameState.Loading, waiting);
        Assert.AreEqual(GameState.Playing, moved);
    }

    [TestMethod]
    public async Task AGameThatLeftTheServerWaitsForItsPositionToChangeAgain()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + Position + Name,
            NotConnected,
            OnTheServer + OwnPlayerActive + Position + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);
        await client.StateAsync(CancellationToken.None);

        var offline = await client.StateAsync(CancellationToken.None);
        var entered = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Offline, offline);
        Assert.AreEqual(GameState.Loading, entered);
    }

    [TestMethod]
    public async Task AGameThatIsNotOnAServerIsOfflineWhenTheChatSaysItIsOnOne()
    {
        using var console = new FakeGameConsole(ChatStart + OnTheServer + NotConnected);

        var state = await Client(console).StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Offline, state);
    }

    [TestMethod]
    public async Task AGameOnTheServerIsPlayingWhenTheChatCarriesThePositionOfALoadingGame()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + ChatStart + NoPosition + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + ChatStart + NoPosition + Position + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);

        var state = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Playing, state);
    }

    [TestMethod]
    public async Task AGameThatKeepsThePositionItCameInWithIsLoadingWhenTheChatCarriesAnotherPosition()
    {
        using var console = new FakeGameConsole(
            OnTheServer + OwnPlayerActive + PositionOnEntry + Name,
            OnTheServer + OwnPlayerActive + ChatStart + Position + PositionOnEntry + Name);

        var client = Client(console);

        await client.StateAsync(CancellationToken.None);

        var state = await client.StateAsync(CancellationToken.None);

        Assert.AreEqual(GameState.Loading, state);
    }

    [TestMethod]
    public async Task TheGameIsStartedWithTheClientPortAndTheAddressInItsArguments()
    {
        // A shell stands for the game: it writes the arguments it was started with to a file.
        var output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        string[] windowsArguments = ["/c", "echo", "+clientport", "{clientPort}", "+connect", "{address}", ">", output];
        string[] linuxArguments = ["-c", "echo \"$@\" > \"$0\"", output, "+clientport", "{clientPort}", "+connect", "{address}"];

        var settings = new GameSettings
        {
            Executable = OperatingSystem.IsWindows() ? "cmd" : "sh",
            Arguments = OperatingSystem.IsWindows() ? windowsArguments : linuxArguments,
            ClientPort = 27667
        };

        var client = new GameClient(settings, TimeProvider.System, NullLogger<GameClient>.Instance);

        client.Start(Address, new VideoFormat());

        var written = await WrittenAsync(output, Address);

        Assert.AreEqual("+clientport 27667 +connect 203.0.113.5:27015", written.Trim());
    }

    [TestMethod]
    public async Task TheGameIsStartedWithoutTheSettingsOfThisProgram()
    {
        // A shell stands for the game: it writes the variables it was started with to a file, and then a word that says it wrote them all.
        var output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        string[] windowsArguments = ["/c", "set", ">", output, "&", "echo", AllWritten, ">>", output];
        string[] linuxArguments = ["-c", $"env > \"$0\"; echo {AllWritten} >> \"$0\"", output];

        var settings = new GameSettings
        {
            Executable = OperatingSystem.IsWindows() ? "cmd" : "sh",
            Arguments = OperatingSystem.IsWindows() ? windowsArguments : linuxArguments
        };

        var client = new GameClient(settings, TimeProvider.System, NullLogger<GameClient>.Instance);

        Environment.SetEnvironmentVariable(SettingVariable, Secret);
        Environment.SetEnvironmentVariable(OtherVariable, Kept);

        try
        {
            client.Start(Address, new VideoFormat());
        }
        finally
        {
            Environment.SetEnvironmentVariable(SettingVariable, null);
            Environment.SetEnvironmentVariable(OtherVariable, null);
        }

        var written = await WrittenAsync(output, AllWritten);

        Assert.Contains(OtherVariable + "=" + Kept, written);
        Assert.DoesNotContain(Secret, written);
        Assert.DoesNotContain(AppConsts.SettingsVariablePrefix, written, StringComparison.OrdinalIgnoreCase);
    }

    // Reads what the shell wrote, once the last thing it writes is there.
    private static async Task<string> WrittenAsync(string output, string end)
    {
        var written = string.Empty;
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (!written.Contains(end) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);

            try
            {
                written = await File.ReadAllTextAsync(output);
            }
            catch (IOException)
            {
                // The shell has not written the file yet, or is still writing it.
            }
        }

        File.Delete(output);

        return written;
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
