namespace L4D2MatchStream.Publishing;

public interface IStreamPublisher
{
    bool IsDrained { get; }

    StreamOpening? Opening { get; }

    void Start(string ingestUrl, TimeSpan delay);

    void Complete();

    Task StopAsync(CancellationToken cancellationToken);
}
