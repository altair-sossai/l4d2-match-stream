namespace L4D2MatchStream.Hub.Models;

public class MatchSummary
{
    public required int Id { get; init; }

    public required DateTimeOffset LastMapAt { get; init; }
}
