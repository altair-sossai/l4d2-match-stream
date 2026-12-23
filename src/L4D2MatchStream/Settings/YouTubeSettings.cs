using L4D2MatchStream.Broadcasts.Enums;

namespace L4D2MatchStream.Settings;

public class YouTubeSettings
{
    public string ClientId { get; init; } = string.Empty;

    public string ClientSecret { get; init; } = string.Empty;

    public string RefreshToken { get; init; } = string.Empty;

    public string StreamTitle { get; init; } = "l4d2-match-stream";

    public BroadcastPrivacy Privacy { get; init; } = BroadcastPrivacy.Public;
}
