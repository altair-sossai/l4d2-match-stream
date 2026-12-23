using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Hub;

public interface IHubClient
{
    Task<ServerLive?> LiveAsync(CancellationToken cancellationToken);
}
