using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public static class Plans
{
    public const string Server = "competitive-1";
    public const string Site = "https://stats.example.com";
    public const string Title = "{campaign} {score} | {server}";

    public static BroadcastPlan Of(string title, BroadcastPrivacy privacy, int delayInSeconds)
    {
        return new BroadcastPlan
        {
            Server = Server,
            Enabled = true,
            Title = title,
            Privacy = privacy,
            MinimumPlayers = 6,
            StartAfterSeconds = 0,
            StopAfterSeconds = 0,
            DelayInSeconds = delayInSeconds
        };
    }

    public static BroadcastPlan Filming(int width, int height, int framesPerSecond, int bitrateInKbps)
    {
        return new BroadcastPlan
        {
            Server = Server,
            Enabled = true,
            Title = Title,
            Privacy = BroadcastPrivacy.Public,
            MinimumPlayers = 6,
            StartAfterSeconds = 0,
            StopAfterSeconds = 0,
            DelayInSeconds = 60,
            VideoWidth = width,
            VideoHeight = height,
            FramesPerSecond = framesPerSecond,
            VideoBitrateInKbps = bitrateInKbps
        };
    }

    public static BroadcastPlan Limited(int? maximumPerMatch)
    {
        return new BroadcastPlan
        {
            Server = Server,
            Enabled = true,
            Title = Title,
            Privacy = BroadcastPrivacy.Public,
            MinimumPlayers = 6,
            StartAfterSeconds = 0,
            StopAfterSeconds = 0,
            DelayInSeconds = 60,
            MaximumPerMatch = maximumPerMatch
        };
    }

    public static BroadcastPlan Detecting(bool enabled, int minimumPlayers, int startAfterSeconds, int stopAfterSeconds)
    {
        return new BroadcastPlan
        {
            Server = Server,
            Enabled = enabled,
            Title = Title,
            Privacy = BroadcastPrivacy.Public,
            MinimumPlayers = minimumPlayers,
            StartAfterSeconds = startAfterSeconds,
            StopAfterSeconds = stopAfterSeconds,
            DelayInSeconds = 60
        };
    }
}
