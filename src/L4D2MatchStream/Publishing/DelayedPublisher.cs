using System.Diagnostics;
using System.Globalization;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Extensions;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Publishing;

public class DelayedPublisher(
    CaptureSettings capture,
    SegmentDirectory directory,
    TimeProvider time,
    ILogger<DelayedPublisher> logger) : IStreamPublisher
{
    private SegmentQueue queue = new(TimeSpan.Zero);
    private CancellationTokenSource? stopping;
    private Task? publishing;
    private Process? process;
    private string run = string.Empty;
    private string ingestUrl = string.Empty;
    private volatile bool finished;
    private volatile bool drained;
    private volatile StreamOpening? opening;
    private DateTimeOffset streamStartedAt;
    private TimeSpan sentBefore;
    private long sentInMicroseconds;

    public bool IsDrained => drained;

    public StreamOpening? Opening => opening;

    public void Start(string url, TimeSpan delay)
    {
        directory.Clear();

        ingestUrl = url;
        finished = false;
        drained = false;
        opening = null;
        sentBefore = TimeSpan.Zero;
        sentInMicroseconds = 0;
        queue = new SegmentQueue(delay);
        stopping = new CancellationTokenSource();

        var token = stopping.Token;

        publishing = Task.Run(() => PublishAsync(token), token);
    }

    public void Complete()
    {
        finished = true;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (stopping is null || publishing is null)
            return;

        await stopping.CancelAsync();
        await publishing;

        // A stream that could not be closed is closed by the next stop, so what was started is only forgotten after it.
        await CloseAsync(cancellationToken);

        stopping.Dispose();
        stopping = null;
        publishing = null;
    }

    private async Task PublishAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!drained)
                await TryStepAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task TryStepAsync(CancellationToken cancellationToken)
    {
        try
        {
            await StepAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "A part of what was captured could not be sent and was left out.");

            await Task.Delay(AppConsts.PublisherRetryInterval, time, cancellationToken);
        }
    }

    private async Task StepAsync(CancellationToken cancellationToken)
    {
        var complete = finished;
        var files = directory.Files();
        var now = time.GetUtcNow();

        queue.Accept(files, complete, now);

        if (queue.TryTakeDue(now, out var segment))
        {
            await SendAsync(segment, cancellationToken);

            return;
        }

        if (complete && queue.IsEmpty)
        {
            drained = true;

            return;
        }

        await Task.Delay(AppConsts.PublisherScanInterval, time, cancellationToken);
    }

    private async Task SendAsync(Segment segment, CancellationToken cancellationToken)
    {
        var bytes = await File.ReadAllBytesAsync(segment.Path, cancellationToken);

        while (!await TryWriteAsync(segment, bytes, cancellationToken))
            await Task.Delay(AppConsts.PublisherRetryInterval, time, cancellationToken);

        File.Delete(segment.Path);
    }

    private async Task<bool> TryWriteAsync(Segment segment, byte[] bytes, CancellationToken cancellationToken)
    {
        try
        {
            var output = await OutputAsync(segment, cancellationToken);
            var size = (bytes.Length + AppConsts.PublishSlices - 1) / AppConsts.PublishSlices;
            var pause = TimeSpan.FromSeconds(capture.SegmentSeconds) / AppConsts.PublishSlices;

            for (var offset = 0; offset < bytes.Length; offset += size)
            {
                var count = Math.Min(size, bytes.Length - offset);

                await output.WriteAsync(bytes.AsMemory(offset, count), cancellationToken);
                await output.FlushAsync(cancellationToken);

                if (!queue.HasDue(time.GetUtcNow()))
                    await Task.Delay(pause, time, cancellationToken);
            }

            return true;
        }
        catch (IOException exception)
        {
            logger.LogWarning("The stream stopped taking data and will be opened again: {Message}", exception.Message);

            await CloseAsync(cancellationToken);

            return false;
        }
    }

    private async Task<Stream> OutputAsync(Segment segment, CancellationToken cancellationToken)
    {
        var segmentRun = segment.Run();

        if (process is { HasExited: false } && run == segmentRun)
            return process.StandardInput.BaseStream;

        await CloseAsync(cancellationToken);

        sentBefore += TimeSpan.FromMicroseconds(Interlocked.Exchange(ref sentInMicroseconds, 0));

        string[] arguments =
        [
            .. AppConsts.FfmpegQuietArguments,
            .. AppConsts.PublishProgressArguments,
            .. AppConsts.PublishInputArguments,
            .. AppConsts.PublishOutputArguments,
            ingestUrl
        ];

        var start = new ProcessStartInfo(capture.FfmpegPath, arguments)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        process = Process.Start(start) ?? throw new IOException("The stream could not be opened.");
        process.ErrorDataReceived += LogWithoutIngest;
        process.OutputDataReceived += FollowSent;
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        run = segmentRun;

        // A stream that was refused sent nothing: the video starts with the first one that is taken.
        if (sentBefore == TimeSpan.Zero)
            streamStartedAt = time.GetUtcNow();

        // A part is known only when it is complete, so its first image is as old as the part is long.
        opening = new StreamOpening
        {
            CapturedAt = segment.CompletedAt - TimeSpan.FromSeconds(capture.SegmentSeconds),
            StreamStartedAt = streamStartedAt,
            SentBefore = sentBefore
        };

        logger.LogInformation("The stream was opened.");

        return process.StandardInput.BaseStream;
    }

    private void FollowSent(object sender, DataReceivedEventArgs line)
    {
        if (line.Data is null || !line.Data.StartsWith(AppConsts.PublishProgressPrefix, StringComparison.Ordinal))
            return;

        if (long.TryParse(line.Data.AsSpan(AppConsts.PublishProgressPrefix.Length), CultureInfo.InvariantCulture, out var microseconds))
            Interlocked.Exchange(ref sentInMicroseconds, microseconds);
    }

    private void LogWithoutIngest(object sender, DataReceivedEventArgs line)
    {
        if (string.IsNullOrEmpty(line.Data))
            return;

        var keyStart = ingestUrl.LastIndexOf(AppConsts.IngestSeparator, StringComparison.Ordinal) + 1;
        var key = ingestUrl[keyStart..];
        var withoutUrl = ingestUrl.Length == 0 ? line.Data : line.Data.Replace(ingestUrl, AppConsts.HiddenIngest);
        var text = key.Length == 0 ? withoutUrl : withoutUrl.Replace(key, AppConsts.HiddenIngest);

        logger.LogWarning("The stream said: {Line}", text);
    }

    private async Task CloseAsync(CancellationToken cancellationToken)
    {
        if (process is null)
            return;

        if (!process.HasExited)
        {
            try
            {
                process.StandardInput.Close();
            }
            catch (IOException)
            {
            }
        }

        // Even a program that already closed is waited for, so the last it said about what was sent is read.
        await process.WaitForExitOrKillAsync(AppConsts.FfmpegExitTimeout, cancellationToken);

        process.Dispose();
        process = null;
    }
}
