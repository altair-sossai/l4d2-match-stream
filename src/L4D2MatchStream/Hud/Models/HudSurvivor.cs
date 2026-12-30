using System.Globalization;
using L4D2MatchStream.Hud.Enums;

namespace L4D2MatchStream.Hud.Models;

public class HudSurvivor
{
    private const float FullHealthUp = 100;
    private const float FullHealthDown = 300;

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

    public bool IsDead => State == SurvivorState.Dead;

    public bool IsDown => State is SurvivorState.Down or SurvivorState.Hanging;

    // The game shows the screen of a player on the last life in black and white.
    public bool IsBlackAndWhite => IsOnLastLife && State == SurvivorState.Up;

    public int TotalHealth => Health + HealthBuffer;

    public float FullHealth => IsDown ? FullHealthDown : FullHealthUp;

    public string Status => State switch
    {
        SurvivorState.Hanging => "HANGING",
        SurvivorState.Down => Falls == 0 ? "1ST DOWN" : "2ND DOWN",
        SurvivorState.Up when !IsOnLastLife && Falls > 0 => string.Create(CultureInfo.InvariantCulture, $"{Falls} DOWN"),
        _ => string.Empty
    };
}
