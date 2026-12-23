using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Models;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeBroadcastService : IBroadcastService
{
    public const string IngestUrl = "rtmp://ingest.example/live/key";

    public List<string> Titles { get; } = [];

    public int Ended { get; private set; }

    public bool FailsToEnd { get; set; }

    public Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken)
    {
        Titles.Add(description.Title);

        var broadcast = new Broadcast
        {
            Id = "broadcast-" + Titles.Count,
            IngestUrl = IngestUrl
        };

        return Task.FromResult(broadcast);
    }

    public Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (FailsToEnd)
            throw new HttpRequestException("YouTube answered 403.");

        Ended++;

        return Task.CompletedTask;
    }
}
