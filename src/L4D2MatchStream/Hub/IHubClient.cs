using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Hub;

public interface IHubClient
{
    Task<BroadcastPlan?> PlanAsync(CancellationToken cancellationToken);

    Task<YouTubeToken?> YouTubeTokenAsync(CancellationToken cancellationToken);

    Task<ServerLive?> LiveAsync(string server, CancellationToken cancellationToken);

    Task<IReadOnlyList<MatchSummary>?> MatchesAsync(string server, CancellationToken cancellationToken);

    Task<MatchDetails?> MatchAsync(int id, CancellationToken cancellationToken);

    Task OnAirAsync(OnAirReport report, CancellationToken cancellationToken);

    Task OffAirAsync(CancellationToken cancellationToken);
}
