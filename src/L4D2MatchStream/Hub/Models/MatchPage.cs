namespace L4D2MatchStream.Hub.Models;

public class MatchPage
{
    public IReadOnlyList<MatchSummary> Items { get; init; } = [];
}
