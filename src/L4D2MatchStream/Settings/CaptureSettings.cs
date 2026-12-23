namespace L4D2MatchStream.Settings;

public class CaptureSettings
{
    public string FfmpegPath { get; init; } = "ffmpeg";

    public string[] InputArguments { get; init; } = [];

    public string[] EncoderArguments { get; init; } = [];

    public int SegmentSeconds { get; init; } = 2;

    public string Directory { get; init; } = string.Empty;
}
