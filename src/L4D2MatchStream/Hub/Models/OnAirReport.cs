namespace L4D2MatchStream.Hub.Models;

public class OnAirReport
{
    public required string VideoId { get; init; }

    public DateTimeOffset? CapturedAt { get; init; }

    public double? PositionInSeconds { get; init; }
}
