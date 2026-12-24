using L4D2MatchStream.Broadcasts.Models;

namespace L4D2MatchStream.Broadcasts;

public interface IBroadcastService
{
    Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken);

    Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken);

    Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken);
}
