using System.Globalization;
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

    public string ShownName => IsBot ? "Bot" : Name;

    public string Asset => Class.ToString().ToLowerInvariant();

    public bool IsDead => State == InfectedState.Dead;

    public bool IsGhost => State == InfectedState.Ghost;

    public bool HasControl => Class == InfectedClass.Tank && State == InfectedState.Up && !IsBot && Control >= 0;

    public string Status
    {
        get
        {
            if (IsDead)
                return SpawnWait > 0 ? string.Create(CultureInfo.InvariantCulture, $"SPAWNING {SpawnWait}") : "SPAWNING";

            if (IsGhost)
                return "GHOST";

            if (HasControl)
                return string.Create(CultureInfo.InvariantCulture, $"CONTROL {Control}%");

            return AbilityWait > 0 ? string.Create(CultureInfo.InvariantCulture, $"ABILITY {AbilityWait}") : string.Empty;
        }
    }
}
