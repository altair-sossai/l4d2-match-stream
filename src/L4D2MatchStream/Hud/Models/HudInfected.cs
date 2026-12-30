using System.Globalization;
using L4D2MatchStream.Hud.Enums;

namespace L4D2MatchStream.Hud.Models;

public record HudInfected
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsBot { get; init; }

    public InfectedClass Class { get; init; }

    public InfectedState State { get; init; }

    public int Health { get; init; }

    public int FullHealth { get; init; }

    public TimeSpan SpawnWait { get; init; }

    public TimeSpan RechargeWait { get; init; }

    public TimeSpan FullRechargeWait { get; init; }

    public int Control { get; init; }

    public int Damage { get; init; }

    public int Ping { get; init; }

    public string ShownName => IsBot ? "Bot" : Name;

    public string Asset => Class.ToString().ToLowerInvariant();

    public bool IsDead => State == InfectedState.Dead;

    public bool IsGhost => State == InfectedState.Ghost;

    public bool HasControl => Class == InfectedClass.Tank && State == InfectedState.Up && !IsBot && Control >= 0;

    public bool IsRecharging => State == InfectedState.Up && !HasControl && RechargeShare > 0;

    public float RechargeShare => FullRechargeWait > TimeSpan.Zero ? (float)Math.Clamp(RechargeWait / FullRechargeWait, 0, 1) : 0;

    private int SpawnSeconds => (int)SpawnWait.TotalSeconds;

    public string Status
    {
        get
        {
            if (IsDead)
                return SpawnSeconds > 0 ? string.Create(CultureInfo.InvariantCulture, $"SPAWNING {SpawnSeconds}") : "SPAWNING";

            if (IsGhost)
                return "GHOST";

            return HasControl ? string.Create(CultureInfo.InvariantCulture, $"CONTROL {Control}%") : string.Empty;
        }
    }
}
