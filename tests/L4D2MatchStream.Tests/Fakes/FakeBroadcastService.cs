using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeBroadcastService : IBroadcastService
{
    public const string IngestUrl = "rtmp://ingest.example/live/key";

    public List<BroadcastPlan> Started { get; } = [];

    public List<string> Titles { get; } = [];

    public List<BroadcastDescription> Updates { get; } = [];

    public int Ended { get; private set; }

    public bool FailsToStart { get; set; }

    public bool FailsToUpdate { get; set; }

    public bool FailsToEnd { get; set; }

    public bool IsLive { get; set; }

    public string? EndedByYouTube { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public int StatusReads { get; private set; }

    public bool FailsToSayWhetherItIsLive { get; set; }

    public List<string?> AllowedOnOtherSites { get; } = [];

    public bool FailsToAllowOnOtherSites { get; set; }

    public int AllowOnOtherSitesTries { get; private set; }

    public Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken)
    {
        Started.Add(plan);
        Titles.Add(description.Title);

        if (FailsToStart)
            throw new HttpRequestException("YouTube answered 403.");

        var broadcast = new Broadcast
        {
            Id = "broadcast-" + Titles.Count,
            IngestUrl = IngestUrl
        };

        return Task.FromResult(broadcast);
    }

    public Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken)
    {
        if (FailsToUpdate)
            throw new HttpRequestException("YouTube answered 403.");

        Updates.Add(description);

        return Task.CompletedTask;
    }

    public Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        StatusReads++;

        if (FailsToSayWhetherItIsLive)
            throw new HttpRequestException("YouTube answered 403.");

        var stage = IsLive ? BroadcastStage.Live : BroadcastStage.Unknown;

        // Only the broadcast YouTube ended is over: the one that comes after it starts from the beginning.
        if (broadcast.Id is not null && broadcast.Id == EndedByYouTube)
            stage = BroadcastStage.Over;

        var status = new LiveStatus
        {
            Stage = stage,
            StartedAt = StartedAt
        };

        return Task.FromResult(status);
    }

    public Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        AllowOnOtherSitesTries++;

        if (FailsToAllowOnOtherSites)
            throw new HttpRequestException("YouTube answered 403.");

        AllowedOnOtherSites.Add(broadcast.Id);

        return Task.CompletedTask;
    }

    public Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (FailsToEnd)
            throw new HttpRequestException("YouTube answered 403.");

        Ended++;

        return Task.CompletedTask;
    }
}
