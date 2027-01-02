namespace L4D2MatchStream.Hud.Models;

public class HudSpectator
{
    // The place in the queue, or zero for who is not in it.
    public int Place { get; init; }

    public string Name { get; init; } = string.Empty;
}
