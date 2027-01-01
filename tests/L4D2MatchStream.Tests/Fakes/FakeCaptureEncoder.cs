using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeCaptureEncoder : ICaptureEncoder
{
    public bool Capturing { get; set; }

    public int Starts { get; private set; }

    public List<VideoFormat> Videos { get; } = [];

    public bool FailsToStart { get; set; }

    public bool FailsToStop { get; set; }

    public bool IsCapturing()
    {
        return Capturing;
    }

    public void Start(VideoFormat video)
    {
        if (FailsToStart)
            throw new IOException("The capture could not be started.");

        Starts++;
        Videos.Add(video);
        Capturing = true;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (FailsToStop)
            throw new IOException("The capture could not be stopped.");

        Capturing = false;

        return Task.CompletedTask;
    }
}
