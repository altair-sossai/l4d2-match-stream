using L4D2MatchStream.Broadcasts.Enums;

namespace L4D2MatchStream.Settings;

public class BroadcastSettings
{
    public BroadcastKind Kind { get; init; } = BroadcastKind.Rtmp;

    public TimeSpan Delay { get; init; } = TimeSpan.FromMinutes(1);

    public string Title { get; init; } = "{server} - {campaign} - {date}";

    public string RtmpUrl { get; init; } = string.Empty;

    public YouTubeSettings YouTube { get; init; } = new();
}
