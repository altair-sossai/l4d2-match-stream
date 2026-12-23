namespace L4D2MatchStream.Capture;

public interface ICaptureEncoder
{
    bool IsCapturing();

    void Start();

    Task StopAsync(CancellationToken cancellationToken);
}
