using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Hub;

public interface IHubClient
{
    Task<ServerLive?> LiveAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<MatchSummary>?> MatchesAsync(CancellationToken cancellationToken);

    Task<MatchDetails?> MatchAsync(int id, CancellationToken cancellationToken);
}
