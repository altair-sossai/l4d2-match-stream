using L4D2MatchStream.Capture;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Capture;

[TestClass]
public class CaptureEncoderTests
{
    private const string StartsFile = "starts.txt";
    private const string Segment = "0001-000000.ts";
    private const string PlainVideo = "plain-video";
    private const string HudInput = "hud-input";
    private const string HudVideo = "hud-video";

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan ProgramLimit = TimeSpan.FromSeconds(30);
    private static readonly VideoFormat Video = new();

    private readonly FakeTimeProvider time = new(Clock.Start);
    private readonly DirectoryInfo segments = Directory.CreateTempSubdirectory();
    private readonly DirectoryInfo programs = Directory.CreateTempSubdirectory();

    [TestCleanup]
    public void RemoveTheFolders()
    {
        segments.Delete(true);
        programs.Delete(true);
    }

    [TestMethod]
    public async Task ACaptureThatWritesNothingForAWhileIsNotCapturing()
    {
        var encoder = Encoder(Capture());

        encoder.Start(Video);

        var started = encoder.IsCapturing();

        time.Advance(AppConsts.CaptureStallTimeout - Clock.Second);

        var waiting = encoder.IsCapturing();

        File.WriteAllBytes(Path.Combine(segments.FullName, Segment), [0]);

        var writing = encoder.IsCapturing();

        time.Advance(AppConsts.CaptureStallTimeout - Clock.Second);

        var afterWriting = encoder.IsCapturing();

        time.Advance(Clock.Second);

        var stalled = encoder.IsCapturing();

        await encoder.StopAsync(CancellationToken.None);

        Assert.IsTrue(started);
        Assert.IsTrue(waiting);
        Assert.IsTrue(writing);
        Assert.IsTrue(afterWriting);
        Assert.IsFalse(stalled);
    }

    [TestMethod]
    public async Task ACaptureWhoseProgramClosedIsNotCapturing()
    {
        var encoder = Encoder(CaptureThatCloses());

        encoder.Start(Video);

        var deadline = DateTime.UtcNow + ProgramLimit;

        while (encoder.IsCapturing() && DateTime.UtcNow < deadline)
            await Task.Delay(Pause);

        var capturing = encoder.IsCapturing();

        await encoder.StopAsync(CancellationToken.None);

        Assert.IsFalse(capturing);
    }

    [TestMethod]
    public async Task ACaptureThatWasStoppedIsNotCapturing()
    {
        var encoder = Encoder(Capture());

        encoder.Start(Video);

        var started = encoder.IsCapturing();

        await encoder.StopAsync(CancellationToken.None);

        Assert.IsTrue(started);
        Assert.IsFalse(encoder.IsCapturing());
    }

    [TestMethod]
    public async Task ACaptureStartedAgainHasThePictureAskedAndWritesAnotherRunOfSegments()
    {
        var encoder = Encoder(Capture());

        encoder.Start(Video);

        await encoder.StopAsync(CancellationToken.None);

        encoder.Start(Video);

        await encoder.StopAsync(CancellationToken.None);

        var starts = File.ReadAllLines(Path.Combine(programs.FullName, StartsFile));

        Assert.HasCount(2, starts);
        Assert.Contains("-video_size 1280x720", starts[0]);
        Assert.Contains("-b:v 6000k", starts[0]);
        Assert.Contains("0001-%06d.ts", starts[0]);
        Assert.Contains("-video_size 1280x720", starts[1]);
        Assert.Contains("0002-%06d.ts", starts[1]);
    }

    [TestMethod]
    public async Task ACaptureThatWroteNothingWithTheHudGoesWithoutItTheNextTime()
    {
        var encoder = Encoder(Capture());

        encoder.Start(Video);

        time.Advance(AppConsts.CaptureStallTimeout);

        await encoder.StopAsync(CancellationToken.None);

        encoder.Start(Video);

        await encoder.StopAsync(CancellationToken.None);

        var starts = File.ReadAllLines(Path.Combine(programs.FullName, StartsFile));

        Assert.HasCount(2, starts);
        Assert.Contains(HudInput, starts[0]);
        Assert.Contains(HudVideo, starts[0]);
        Assert.DoesNotContain(PlainVideo, starts[0]);
        Assert.Contains(PlainVideo, starts[1]);
        Assert.DoesNotContain(HudInput, starts[1]);
        Assert.DoesNotContain(HudVideo, starts[1]);
    }

    [TestMethod]
    public async Task ACaptureThatWroteWithTheHudKeepsItTheNextTime()
    {
        var encoder = Encoder(Capture());

        encoder.Start(Video);

        File.WriteAllBytes(Path.Combine(segments.FullName, Segment), [0]);

        time.Advance(AppConsts.CaptureStallTimeout);

        await encoder.StopAsync(CancellationToken.None);

        encoder.Start(Video);

        await encoder.StopAsync(CancellationToken.None);

        var starts = File.ReadAllLines(Path.Combine(programs.FullName, StartsFile));

        Assert.HasCount(2, starts);
        Assert.Contains(HudVideo, starts[0]);
        Assert.Contains(HudVideo, starts[1]);
    }

    // Stands for ffmpeg: it writes what it was started with and goes on until it is given a key, as ffmpeg does with the one that closes it.
    private string Capture()
    {
        if (OperatingSystem.IsWindows())
        {
            var command = Path.Combine(programs.FullName, "capture.cmd");

            File.WriteAllText(command, $"@>>\"%~dp0{StartsFile}\" echo %*\r\n@set /p key=\r\n");

            return command;
        }

        var script = Path.Combine(programs.FullName, "capture.sh");

        File.WriteAllText(script, $"#!/bin/sh\necho \"$@\" >> \"$(dirname \"$0\")/{StartsFile}\"\ndd bs=1 count=1 >/dev/null 2>&1\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        return script;
    }

    // Stands for an ffmpeg that closes by itself as soon as it starts.
    private string CaptureThatCloses()
    {
        if (OperatingSystem.IsWindows())
        {
            var command = Path.Combine(programs.FullName, "closes.cmd");

            File.WriteAllText(command, "@exit /b 0\r\n");

            return command;
        }

        var script = Path.Combine(programs.FullName, "closes.sh");

        File.WriteAllText(script, "#!/bin/sh\nexit 0\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        return script;
    }

    private CaptureEncoder Encoder(string ffmpeg)
    {
        var settings = new CaptureSettings
        {
            FfmpegPath = ffmpeg,
            InputArguments = ["-video_size", "{width}x{height}"],
            VideoArguments = [PlainVideo],
            HudInputArguments = [HudInput],
            HudVideoArguments = [HudVideo],
            EncoderArguments = ["-b:v", "{videoBitrate}k"],
            Directory = segments.FullName
        };

        var directory = new SegmentDirectory(settings);

        return new CaptureEncoder(settings, new HudSettings(), directory, new FakeBroadcastHud(), time, NullLogger<CaptureEncoder>.Instance);
    }
}
