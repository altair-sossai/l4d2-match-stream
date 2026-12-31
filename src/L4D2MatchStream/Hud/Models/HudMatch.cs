using L4D2MatchStream.Hud.Enums;

namespace L4D2MatchStream.Hud.Models;

public record HudMatch
{
    public HudPhase Phase { get; init; }

    public int Half { get; init; }

    public int Chapter { get; init; }

    public int Chapters { get; init; }

    public int SurvivorScore { get; init; }

    public int InfectedScore { get; init; }

    public int Distance { get; init; }

    public int FullDistance { get; init; }

    public int Bonus { get; init; }

    public int FullBonus { get; init; }

    public int Progress { get; init; }

    public TankPlan Tank { get; init; }

    public int TankAt { get; init; }

    public int WitchAt { get; init; }

    public int TankControl { get; init; }

    public int WatchedPlayer { get; init; }
}
