using L4D2MatchStream.Publishing;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeStreamPublisher : IStreamPublisher
{
    public bool IsDrained { get; set; }

    public StreamOpening? Opening { get; set; }

    public string? IngestUrl { get; private set; }

    public TimeSpan Delay { get; private set; }

    public bool IsComplete { get; private set; }

    public bool IsStopped { get; private set; }

    public int Starts { get; private set; }

    public void Start(string ingestUrl, TimeSpan delay)
    {
        Starts++;
        IngestUrl = ingestUrl;
        Delay = delay;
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
