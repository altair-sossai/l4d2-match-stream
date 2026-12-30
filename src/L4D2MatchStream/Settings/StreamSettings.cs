namespace L4D2MatchStream.Settings;

public class StreamSettings
{
    public HubSettings Hub { get; init; } = new();

    public GameSettings Game { get; init; } = new();

    public CaptureSettings Capture { get; init; } = new();

    public BroadcastSettings Broadcast { get; init; } = new();

    public AddonSettings Addons { get; init; } = new();

    public HudSettings Hud { get; init; } = new();
}
