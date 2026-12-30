using System.Diagnostics;
using System.Globalization;
using L4D2MatchStream.Extensions;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Capture;

public class CaptureEncoder(CaptureSettings settings, HudSettings hudSettings, SegmentDirectory directory, IBroadcastHud hud, TimeProvider time, ILogger<CaptureEncoder> logger) : ICaptureEncoder
{
    private Process? process;

    private DateTimeOffset progressedAt;
    private string lastSegment = string.Empty;
    private string segmentBefore = string.Empty;
    private bool hasHud;
    private bool refusesTheHud;

    public bool IsCapturing()
    {
        if (process is not { HasExited: false })
            return false;

        var now = time.GetUtcNow();
        var newest = directory.Newest();

        if (newest != lastSegment)
        {
            lastSegment = newest;
            progressedAt = now;
        }

        return now - progressedAt < AppConsts.CaptureStallTimeout;
    }

    public void Start(VideoFormat video)
    {
        process?.Dispose();

        hasHud = !refusesTheHud && hud.Start(video);
        segmentBefore = directory.Newest();

        var frame = new HudFrame(video);
        string[] hudInput = hasHud ? settings.HudInputArguments : [];
        var videoArguments = hasHud ? settings.HudVideoArguments : settings.VideoArguments;
        var seconds = settings.SegmentSeconds.ToString(CultureInfo.InvariantCulture);
        var keyFrames = string.Format(CultureInfo.InvariantCulture, AppConsts.KeyFrameExpression, seconds);

        string[] arguments =
        [
            .. AppConsts.FfmpegQuietArguments,
            .. settings.InputArguments.Select(video.Fill),
            .. hudInput.Select(argument => frame.Fill(video.Fill(argument), hudSettings.Image)),
            .. videoArguments.Select(argument => frame.Fill(video.Fill(argument), hudSettings.Image)),
            .. settings.EncoderArguments.Select(video.Fill),
            "-force_key_frames",
            keyFrames,
            .. AppConsts.SegmentArguments,
            seconds,
            directory.NextPattern()
        ];

        var start = new ProcessStartInfo(settings.FfmpegPath, arguments)
        {
            UseShellExecute = false,
            RedirectStandardInput = true
        };

        process = Process.Start(start);
        progressedAt = time.GetUtcNow();
        lastSegment = string.Empty;

        logger.LogInformation("The capture was started at {Width}x{Height}, {FramesPerSecond} frames per second and {Bitrate} kbps.", video.Width, video.Height, video.FramesPerSecond, video.BitrateInKbps);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (process is null)
            return;

        // A capture that wrote nothing with the HUD may be refusing it, and would go on refusing it at every new start.
        var isStuck = process.HasExited || time.GetUtcNow() - progressedAt >= AppConsts.CaptureStallTimeout;

        if (hasHud && isStuck && directory.Newest() == segmentBefore)
        {
            refusesTheHud = true;

            logger.LogWarning("The capture wrote nothing with the HUD: the next one goes without it.");
        }

        if (!process.HasExited)
        {
            await process.StandardInput.WriteAsync(AppConsts.EncoderQuitKey);
            await process.StandardInput.FlushAsync(cancellationToken);
            await process.WaitForExitOrKillAsync(AppConsts.FfmpegExitTimeout, cancellationToken);
        }

        process.Dispose();
        process = null;

        hud.Stop();

        logger.LogInformation("The capture was stopped.");
    }
}
