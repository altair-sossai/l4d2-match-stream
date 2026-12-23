namespace L4D2MatchStream.Publishing;

public interface IStreamPublisher
{
    bool IsDrained { get; }

    void Start(string ingestUrl);

    void Complete();

    Task StopAsync(CancellationToken cancellationToken);
}
