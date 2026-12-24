using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeHubClient : IHubClient
{
    public ServerLive? Live { get; set; }

    public List<MatchDetails> Matches { get; } = [];

    public bool IsOffline { get; set; }

    public int MatchReads { get; private set; }

    public Task<ServerLive?> LiveAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Live);
    }

    public Task<IReadOnlyList<MatchSummary>?> MatchesAsync(CancellationToken cancellationToken)
    {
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
}
