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

    public TimeSpan Delay()
    {
        var seconds = Math.Clamp(DelayInSeconds, AppConsts.MinimumDelaySeconds, AppConsts.MaximumDelaySeconds);

        return TimeSpan.FromSeconds(seconds);
    }

    public VideoFormat VideoOr(VideoFormat fallback)
    {
        return new VideoFormat
        {
            Width = VideoWidth ?? fallback.Width,
            Height = VideoHeight ?? fallback.Height,
            FramesPerSecond = FramesPerSecond ?? fallback.FramesPerSecond,
            BitrateInKbps = VideoBitrateInKbps ?? fallback.BitrateInKbps
        };
    }
}
