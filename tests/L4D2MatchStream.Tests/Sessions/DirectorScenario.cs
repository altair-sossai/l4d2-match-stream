using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Matches;
using L4D2MatchStream.Sessions;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Sessions;

public class DirectorScenario
{
    public static readonly TimeSpan Delay = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan SettingsInterval = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(90);
    public static readonly string[] ConnectedCommands = ["gameui_hide", "net_graph 0"];

    public static readonly VideoFormat Video = new()
    {
        Width = 1280,
        Height = 720,
        FramesPerSecond = 60,
        BitrateInKbps = 6000
    };

    private static readonly TimeSpan Tick = Clock.Second;

    public DirectorScenario() : this([])
    {
    }

    public DirectorScenario(string[] startCommands)
    {
        var hubSettings = new HubSettings
        {
            PollInterval = Tick,
            SettingsInterval = SettingsInterval
        };

        var gameSettings = new GameSettings
        {
            StartCommands = startCommands,
            ConnectedCommands = ConnectedCommands,
            StartTimeout = StartTimeout,
            CheckInterval = CheckInterval,
            JoinTimeout = JoinTimeout
        };

        var captureSettings = new CaptureSettings
        {
            Video = Video
        };

        var detector = new MatchDetector();
        var writer = new BroadcastWriter(hubSettings);
        var journal = new BroadcastJournal(Hub, Broadcasts, writer, hubSettings, Time, NullLogger<BroadcastJournal>.Instance);
        var announcer = new BroadcastAnnouncer(Hub, Broadcasts, Publisher, Time, NullLogger<BroadcastAnnouncer>.Instance);

        Hub.Plan = Plans.Of(Plans.Title, BroadcastPrivacy.Public, (int)Delay.TotalSeconds);

        Director = new StreamDirector(Hub, detector, Game, Encoder, Hud, Publisher, Broadcasts, journal, announcer, hubSettings, gameSettings, captureSettings, Time, NullLogger<StreamDirector>.Instance);
    }

    public FakeTimeProvider Time { get; } = new(Clock.Start);

    public FakeHubClient Hub { get; } = new();

    public FakeGameClient Game { get; } = new();

    public FakeCaptureEncoder Encoder { get; } = new();

    public FakeBroadcastHud Hud { get; } = new();

    public FakeStreamPublisher Publisher { get; } = new();

    public FakeBroadcastService Broadcasts { get; } = new();

    public StreamDirector Director { get; }

    public void MatchStarts()
    {
        Hub.Live = Servers.Live(8, 0, ServerState.Online);
    }

    public void MatchEnds()
    {
        Hub.Live = Servers.Live(0, 0, ServerState.Online);
    }

    public async Task RunAsync(TimeSpan duration)
    {
        var ticks = (int)(duration / Tick);

        for (var tick = 0; tick < ticks; tick++)
        {
            await Director.TickAsync(CancellationToken.None);

            Time.Advance(Tick);
        }
    }

    public async Task GoLiveAsync()
    {
        MatchStarts();

        await RunAsync(Tick);

        Game.IsConnected = true;

        await RunAsync(CheckInterval + Tick + Tick);
    }
}
