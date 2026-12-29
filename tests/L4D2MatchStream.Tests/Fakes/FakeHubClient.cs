using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeHubClient : IHubClient
{
    public BroadcastPlan? Plan { get; set; }

    public YouTubeToken? Token { get; set; }

    public ServerLive? Live { get; set; }

    public List<MatchDetails> Matches { get; } = [];

    public bool IsOffline { get; set; }

    public int PlanReads { get; private set; }

    public int TokenReads { get; private set; }

    public List<string> LiveAsked { get; } = [];

    public List<string> MatchesAsked { get; } = [];

    public int MatchReads { get; private set; }

    public List<OnAirReport> OnAir { get; } = [];

    public int OffAir { get; private set; }

    public Task<BroadcastPlan?> PlanAsync(CancellationToken cancellationToken)
    {
        PlanReads++;

        return Task.FromResult(Plan);
    }

    public Task<YouTubeToken?> YouTubeTokenAsync(CancellationToken cancellationToken)
    {
        TokenReads++;

        return Task.FromResult(Token);
    }

    public Task<ServerLive?> LiveAsync(string server, CancellationToken cancellationToken)
    {
        LiveAsked.Add(server);

        return Task.FromResult(Live);
    }

    public Task<IReadOnlyList<MatchSummary>?> MatchesAsync(string server, CancellationToken cancellationToken)
    {
        MatchesAsked.Add(server);

        if (IsOffline)
            return Task.FromResult<IReadOnlyList<MatchSummary>?>(null);

        var summaries = Matches.Select(match => new MatchSummary
        {
            Id = match.Id,
            LastMapAt = match.LastMapAt
        });

        return Task.FromResult<IReadOnlyList<MatchSummary>?>(summaries.ToList());
    }

    public Task<MatchDetails?> MatchAsync(int id, CancellationToken cancellationToken)
    {
        MatchReads++;

        var match = Matches.FirstOrDefault(match => match.Id == id);

        return Task.FromResult(match);
    }

    public Task OnAirAsync(OnAirReport report, CancellationToken cancellationToken)
    {
        OnAir.Add(report);

        return Task.CompletedTask;
    }

    public Task OffAirAsync(CancellationToken cancellationToken)
    {
        OffAir++;

        return Task.CompletedTask;
    }
}
