namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string YouTubeStreamsUrl = "https://www.googleapis.com/youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails";
    public const string YouTubeOwnStreamsUrl = YouTubeStreamsUrl + "&mine=true&maxResults=50";
    public const string YouTubeBroadcastsUrl = "https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet,status,contentDetails";
    public const string YouTubeSnippetUrl = "https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet";
    public const string YouTubeBindUrl = "https://www.googleapis.com/youtube/v3/liveBroadcasts/bind?part=id,contentDetails&id={0}&streamId={1}";
    public const string YouTubeCompleteUrl = "https://www.googleapis.com/youtube/v3/liveBroadcasts/transition?part=id,status&broadcastStatus=complete&id={0}";
    public const string YouTubeVideoStatusUrl = "https://www.googleapis.com/youtube/v3/videos?part=id,status";
    public const string YouTubeVideoUrl = YouTubeVideoStatusUrl + "&id={0}";
    public const string YouTubeStatusUrl = "https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet,status&id={0}";
    public const string YouTubeDeleteUrl = "https://www.googleapis.com/youtube/v3/liveBroadcasts?id={0}";
    public const string YouTubeCreatedStatus = "created";
    public const string YouTubeReadyStatus = "ready";
    public const string YouTubeLiveStatus = "live";
    public const string YouTubeCompleteStatus = "complete";
    public static readonly string[] YouTubeVideoStatusFields = ["privacyStatus", "license", "publicStatsViewable", "selfDeclaredMadeForKids"];
    public const string YouTubeBearerScheme = "Bearer";
    public const string YouTubeIngestionType = "rtmp";
    public const string YouTubeVariable = "variable";
    public const string YouTubeLatency = "normal";
    public const string YouTubeDateFormat = "O";
    public const string IngestSeparator = "/";
    public const long YouTubeResponseMaxBytes = 1024 * 1024;

    public static readonly TimeSpan YouTubeTimeout = TimeSpan.FromSeconds(30);
}
