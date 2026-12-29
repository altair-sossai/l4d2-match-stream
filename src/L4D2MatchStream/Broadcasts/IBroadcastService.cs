using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Broadcasts;

public interface IBroadcastService
{
    Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken);

    Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken);

    Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken);

    Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken);

    Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken);
}
