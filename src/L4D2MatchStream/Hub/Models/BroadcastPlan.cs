using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Hub.Models;

public class BroadcastPlan
{
    public required string Server { get; init; }

    public required bool Enabled { get; init; }

    public required string Title { get; init; }

    public required BroadcastPrivacy Privacy { get; init; }

    public required int MinimumPlayers { get; init; }

    public required int StartAfterSeconds { get; init; }

    public required int StopAfterSeconds { get; init; }

    public required int DelayInSeconds { get; init; }

    public int? VideoWidth { get; init; }

    public int? VideoHeight { get; init; }

    public int? FramesPerSecond { get; init; }

    public int? VideoBitrateInKbps { get; init; }

    public int? MaximumPerMatch { get; init; }

    public TimeSpan Delay()
    {
        var seconds = Math.Clamp(DelayInSeconds, AppConsts.MinimumDelaySeconds, AppConsts.MaximumDelaySeconds);

        return TimeSpan.FromSeconds(seconds);
    }

    // A site older than this field does not send it.
    public int BroadcastsPerMatch()
    {
        return Math.Clamp(MaximumPerMatch ?? AppConsts.DefaultBroadcastsPerMatch, AppConsts.MinimumBroadcastsPerMatch, AppConsts.MaximumBroadcastsPerMatch);
    }

    public VideoFormat VideoOr(VideoFormat fallback)
    {
        return new VideoFormat
        {
            Width = Math.Clamp(VideoWidth ?? fallback.Width, AppConsts.MinimumVideoWidth, AppConsts.MaximumVideoWidth),
            Height = Math.Clamp(VideoHeight ?? fallback.Height, AppConsts.MinimumVideoHeight, AppConsts.MaximumVideoHeight),
            FramesPerSecond = Math.Clamp(FramesPerSecond ?? fallback.FramesPerSecond, AppConsts.MinimumFramesPerSecond, AppConsts.MaximumFramesPerSecond),
            BitrateInKbps = Math.Clamp(VideoBitrateInKbps ?? fallback.BitrateInKbps, AppConsts.MinimumVideoBitrateInKbps, AppConsts.MaximumVideoBitrateInKbps)
        };
    }
}
