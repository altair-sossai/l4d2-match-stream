using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudText(string text, float size, SKColor color)
{
    public string Text { get; } = text;

    public float Size { get; } = size;

    public SKColor Color { get; } = color;

    public float MaxWidth { get; init; } = float.MaxValue;

    public SKColor Shadow { get; init; } = HudColors.Shadow;
}
