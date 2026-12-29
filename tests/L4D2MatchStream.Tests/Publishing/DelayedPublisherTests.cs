using L4D2MatchStream.Capture;
using L4D2MatchStream.Publishing;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Publishing;

[TestClass]
public class DelayedPublisherTests
{
    private const string MissingFfmpeg = "ffmpeg-that-does-not-exist";
    private const string Segment = "0001-000000.ts";
    private const string NextSegment = "0001-000001.ts";
    private const string SegmentOfTheNextRun = "0002-000000.ts";

    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(60);

    [TestMethod]
    public async Task ASegmentThatCannotBeSentIsLeftOutAndThePublisherGoesOn()
    {
        var folder = Directory.CreateTempSubdirectory();

        var capture = new CaptureSettings
        {
            FfmpegPath = MissingFfmpeg,
            Directory = folder.FullName
        };

        var time = new FakeTimeProvider();
        var directory = new SegmentDirectory(capture);
        var publisher = new DelayedPublisher(capture, directory, time, NullLogger<DelayedPublisher>.Instance);

        publisher.Start(FakeBroadcastService.IngestUrl, TimeSpan.Zero);

        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, Segment), [0]);

        publisher.Complete();

        await Clock.AdvanceUntilAsync(time, () => publisher.IsDrained);

        await publisher.StopAsync(CancellationToken.None);

        folder.Delete(true);

        Assert.IsTrue(publisher.IsDrained);
        Assert.IsNull(publisher.Opening);
    }

    [TestMethod]
    public async Task ThePublisherSaysWhenWhatItSendsWasCaptured()
    {
        var folder = Directory.CreateTempSubdirectory();

        // Any program that starts and closes stands for a stream that YouTube cuts.
        var capture = new CaptureSettings
        {
            FfmpegPath = "dotnet",
            Directory = folder.FullName
        };

        var time = new FakeTimeProvider(Clock.Start);
        var directory = new SegmentDirectory(capture);
        var publisher = new DelayedPublisher(capture, directory, time, NullLogger<DelayedPublisher>.Instance);

        publisher.Start(FakeBroadcastService.IngestUrl, Delay);

        var before = publisher.Opening;

        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, Segment), [0]);

        publisher.Complete();

        await Clock.AdvanceUntilAsync(time, () => publisher.Opening is not null);

        var opening = publisher.Opening;

        await publisher.StopAsync(CancellationToken.None);

        folder.Delete(true);

        Assert.IsNull(before);
        Assert.IsNotNull(opening);
        Assert.IsGreaterThanOrEqualTo(Delay + TimeSpan.FromSeconds(capture.SegmentSeconds), opening.StreamStartedAt - opening.CapturedAt);
        Assert.AreEqual(TimeSpan.Zero, opening.SentBefore);
    }

    [TestMethod]
    public async Task AStreamOpenedAgainGoesOnFromWhatWasSentAndNotFromTheClock()
    {
        var folder = Directory.CreateTempSubdirectory();
        var programs = Directory.CreateTempSubdirectory();

        var capture = new CaptureSettings
        {
            FfmpegPath = await SenderAsync(programs.FullName),
            Directory = folder.FullName
        };

        var time = new FakeTimeProvider(Clock.Start);
        var directory = new SegmentDirectory(capture);
        var publisher = new DelayedPublisher(capture, directory, time, NullLogger<DelayedPublisher>.Instance);

        publisher.Start(FakeBroadcastService.IngestUrl, TimeSpan.Zero);

        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, Segment), [0]);
        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, NextSegment), [0]);
        await Clock.AdvanceUntilAsync(time, () => publisher.Opening is not null);

        var first = publisher.Opening;

        // The capture that started again writes a part of another run, and the stream is opened again for it.
        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, SegmentOfTheNextRun), [0]);

        publisher.Complete();

        await Clock.AdvanceUntilAsync(time, () => publisher.IsDrained);

        var second = publisher.Opening;

        await publisher.StopAsync(CancellationToken.None);

        folder.Delete(true);
        programs.Delete(true);

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.AreEqual(TimeSpan.Zero, first.SentBefore);
        Assert.IsGreaterThan(first.CapturedAt, second.CapturedAt);
        Assert.AreEqual(first.StreamStartedAt, second.StreamStartedAt);
        Assert.AreEqual(TimeSpan.FromSeconds(4), second.SentBefore);
    }

    // Stands for ffmpeg: takes what it is given and says, as ffmpeg does, how much video it sent.
    private static async Task<string> SenderAsync(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            var command = Path.Combine(folder, "sender.cmd");

            await File.WriteAllTextAsync(command, "@findstr x >nul\r\n@echo out_time_us=N/A\r\n@echo out_time_us=4000000\r\n@echo progress=end\r\n");

            return command;
        }

        var script = Path.Combine(folder, "sender.sh");

        await File.WriteAllTextAsync(script, "#!/bin/sh\ncat >/dev/null\necho out_time_us=N/A\necho out_time_us=4000000\necho progress=end\n");

        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        return script;
    }
}
