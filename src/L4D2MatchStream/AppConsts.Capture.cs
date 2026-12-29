namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string RunFormat = "D4";
    public const int RunDigits = 4;
    public const string SegmentNumberPattern = "-%06d.ts";
    public const string SegmentSearchPattern = "*.ts";
    public const string KeyFrameExpression = "expr:gte(t,n_forced*{0})";
    public const string EncoderQuitKey = "q";
    public const int PublishSlices = 8;
    public const string PublishProgressPrefix = "out_time_us=";
    public const string HiddenIngest = "<hidden>";
    public const string WidthPlaceholder = "{width}";
    public const string HeightPlaceholder = "{height}";
    public const string FramesPerSecondPlaceholder = "{framesPerSecond}";
    public const string VideoBitratePlaceholder = "{videoBitrate}";
    public const string VideoBufferPlaceholder = "{videoBuffer}";
    public const int VideoBufferSeconds = 2;

    public static readonly string[] FfmpegQuietArguments = ["-hide_banner", "-loglevel", "warning", "-nostats"];
    public static readonly string[] SegmentArguments = ["-f", "segment", "-segment_format", "mpegts", "-segment_format_options", "mpegts_flags=+initial_discontinuity", "-segment_time"];
    public static readonly string[] PublishProgressArguments = ["-progress", "pipe:1"];
    public static readonly string[] PublishInputArguments = ["-f", "mpegts", "-i", "pipe:0"];
    public static readonly string[] PublishOutputArguments = ["-c", "copy", "-bsf:a", "aac_adtstoasc", "-flvflags", "aac_seq_header_detect", "-f", "flv"];

    public static readonly TimeSpan FfmpegExitTimeout = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan CaptureStallTimeout = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan PublisherScanInterval = TimeSpan.FromMilliseconds(250);
    public static readonly TimeSpan PublisherRetryInterval = TimeSpan.FromSeconds(2);
}
