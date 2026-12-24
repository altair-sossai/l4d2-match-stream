using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeCaptureEncoder : ICaptureEncoder
{
    public bool Capturing { get; set; }

    public int Starts { get; private set; }

    public bool FailsToStart { get; set; }

    public bool IsCapturing()
    {
        return Capturing;
    }

    public void Start()
    {
        if (FailsToStart)
            throw new IOException("The capture could not be started.");

        Starts++;
        Capturing = true;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Capturing = false;

        return Task.CompletedTask;
    }
}
