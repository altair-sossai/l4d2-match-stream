using L4D2MatchStream.Hud.Enums;

namespace L4D2MatchStream.Hud.Models;

public class HudInfected
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsBot { get; init; }

    public InfectedClass Class { get; init; }

    public InfectedState State { get; init; }

    public int Health { get; init; }

    public int FullHealth { get; init; }

    public int SpawnWait { get; init; }

    public int AbilityWait { get; init; }

    public int Control { get; init; }

    public int Damage { get; init; }

    public int Ping { get; init; }
}
