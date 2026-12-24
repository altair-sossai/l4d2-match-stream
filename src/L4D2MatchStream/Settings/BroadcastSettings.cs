using L4D2MatchStream.Broadcasts.Enums;

namespace L4D2MatchStream.Settings;

public class BroadcastSettings
{
    public BroadcastKind Kind { get; init; } = BroadcastKind.Rtmp;

    public string RtmpUrl { get; init; } = string.Empty;
}
