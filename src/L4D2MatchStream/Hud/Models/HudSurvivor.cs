using L4D2MatchStream.Hud.Enums;

namespace L4D2MatchStream.Hud.Models;

public class HudSurvivor
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Character { get; init; } = string.Empty;

    public SurvivorState State { get; init; }

    public int Health { get; init; }

    public int HealthBuffer { get; init; }

    public int Falls { get; init; }

    public bool IsOnLastLife { get; init; }

    public int Ping { get; init; }

    public string Primary { get; init; } = string.Empty;

    public IReadOnlyList<string> Kit { get; init; } = [];
}
