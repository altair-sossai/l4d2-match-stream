using L4D2MatchStream.Publishing;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeStreamPublisher : IStreamPublisher
{
    public bool IsDrained { get; set; }

    public string? IngestUrl { get; private set; }

    public bool IsComplete { get; private set; }

    public bool IsStopped { get; private set; }

    public void Start(string ingestUrl)
    {
        IngestUrl = ingestUrl;
        IsComplete = false;
        IsStopped = false;
    }

    public void Complete()
    {
        IsComplete = true;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        IsStopped = true;

        return Task.CompletedTask;
    }
}
