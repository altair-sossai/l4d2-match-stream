namespace L4D2MatchStream.Capture;

public interface ICaptureEncoder
{
    bool IsCapturing();

    void Start(VideoFormat video);

    Task StopAsync(CancellationToken cancellationToken);
}
