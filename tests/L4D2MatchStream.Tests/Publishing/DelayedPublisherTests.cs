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
        Assert.IsGreaterThanOrEqualTo(Delay + TimeSpan.FromSeconds(capture.SegmentSeconds), opening.SentAt - opening.CapturedAt);
    }
}
