namespace L4D2MatchStream.Settings;

public class MatchSettings
{
    public int MinimumPlayers { get; init; } = 6;

    public TimeSpan StartAfter { get; init; } = TimeSpan.FromSeconds(30);

    public TimeSpan StopAfter { get; init; } = TimeSpan.FromMinutes(5);
}
