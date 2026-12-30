using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Settings;

public class CaptureSettings
{
    public string FfmpegPath { get; init; } = "ffmpeg";

    public string[] InputArguments { get; init; } = [];

    public string[] VideoArguments { get; init; } = [];

    // What goes with the HUD: its image as one more input, and the filters that put it over the game in the place of the ones above.
    public string[] HudInputArguments { get; init; } = [];

    public string[] HudVideoArguments { get; init; } = [];

    public string[] EncoderArguments { get; init; } = [];

    public VideoFormat Video { get; init; } = new();

    public int SegmentSeconds { get; init; } = 2;

    public string Directory { get; init; } = string.Empty;
}
