using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Broadcasts;

public class RtmpBroadcastService(BroadcastSettings settings) : IBroadcastService
{
    public Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken)
    {
        var broadcast = new Broadcast
        {
            IngestUrl = settings.RtmpUrl
        };

        return Task.FromResult(broadcast);
    }

    public Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.FromResult(new LiveStatus());
    }

    public Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
