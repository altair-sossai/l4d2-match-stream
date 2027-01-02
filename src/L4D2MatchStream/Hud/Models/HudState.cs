namespace L4D2MatchStream.Hud.Models;

public record HudState
{
    // The lines this state was read from: two states with the same lines are drawn the same.
    public required string Source { get; init; }

    public required HudMatch Match { get; init; }

    public string NextTank { get; init; } = string.Empty;

    public IReadOnlyList<HudSurvivor> Survivors { get; init; } = [];

    public IReadOnlyList<HudInfected> Infected { get; init; } = [];

    // A Tank left to a bot is one more besides the players of the team, and has no place among them.
    public HudInfected? Tank { get; init; }

    // Everyone who watches: the list has only the first ones.
    public int SpectatorCount { get; init; }

    public IReadOnlyList<HudSpectator> Spectators { get; init; } = [];

    public IReadOnlyList<HudInfected> InfectedRows => Tank is null || Infected.Contains(Tank) ? Infected : [.. Infected, Tank];
}
