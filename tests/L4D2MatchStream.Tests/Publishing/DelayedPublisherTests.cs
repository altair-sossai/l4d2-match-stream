using L4D2MatchStream.Capture;
using L4D2MatchStream.Publishing;
using L4D2MatchStream.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Publishing;

[TestClass]
public class DelayedPublisherTests
{
    private const string IngestUrl = "rtmp://ingest.example/live/key";
    private const string MissingFfmpeg = "ffmpeg-that-does-not-exist";
    private const string Segment = "0001-000000.ts";
    private const int Steps = 2000;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(1);

    [TestMethod]
    public async Task ASegmentThatCannotBeSentIsLeftOutAndThePublisherGoesOn()
    {
        var folder = Directory.CreateTempSubdirectory();

        var capture = new CaptureSettings
        {
            FfmpegPath = MissingFfmpeg,
            Directory = folder.FullName
        };

        var broadcast = new BroadcastSettings
        {
            Delay = TimeSpan.Zero
        };

        var time = new FakeTimeProvider();
        var directory = new SegmentDirectory(capture);
        var publisher = new DelayedPublisher(capture, broadcast, directory, time, NullLogger<DelayedPublisher>.Instance);

        publisher.Start(IngestUrl);

        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, Segment), [0]);

        publisher.Complete();

        for (var step = 0; step < Steps && !publisher.IsDrained; step++)
        {
            time.Advance(Second);

            await Task.Delay(Pause);
        }

        await publisher.StopAsync(CancellationToken.None);

        folder.Delete(true);

        Assert.IsTrue(publisher.IsDrained);
    }
}
