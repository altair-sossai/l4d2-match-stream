using System.Diagnostics;
using System.Globalization;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Capture;

public class CaptureEncoder(CaptureSettings settings, SegmentDirectory directory, TimeProvider time, ILogger<CaptureEncoder> logger) : ICaptureEncoder
{
    private Process? process;

    private DateTimeOffset progressedAt;
    private string lastSegment = string.Empty;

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

        var seconds = settings.SegmentSeconds.ToString(CultureInfo.InvariantCulture);
        var keyFrames = string.Format(CultureInfo.InvariantCulture, AppConsts.KeyFrameExpression, seconds);

        string[] arguments =
        [
            .. AppConsts.FfmpegQuietArguments,
            .. settings.InputArguments.Select(video.Fill),
            .. settings.EncoderArguments.Select(video.Fill),
            "-force_key_frames",
            keyFrames,
            .. AppConsts.SegmentArguments,
            seconds,
            directory.NextPattern()
        ];

        var start = new ProcessStartInfo
        {
            FileName = settings.FfmpegPath,
            UseShellExecute = false,
            RedirectStandardInput = true
        };

        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        process = Process.Start(start);
        progressedAt = time.GetUtcNow();
        lastSegment = string.Empty;

        logger.LogInformation("The capture was started at {Width}x{Height}, {FramesPerSecond} frames per second and {Bitrate} kbps.", video.Width, video.Height, video.FramesPerSecond, video.BitrateInKbps);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (process is null)
            return;

        if (!process.HasExited)
        {
            await process.StandardInput.WriteAsync(AppConsts.EncoderQuitKey);
            await process.StandardInput.FlushAsync(cancellationToken);

            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            waiting.CancelAfter(AppConsts.FfmpegExitTimeout);

            try
            {
                await process.WaitForExitAsync(waiting.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                process.Kill(true);
            }
        }

        process.Dispose();
        process = null;

        logger.LogInformation("The capture was stopped.");
    }
}
