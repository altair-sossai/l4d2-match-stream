using L4D2MatchStream.Hud.Enums;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudText(string text, HudTypeface typeface, float size, SKColor color)
{
    public string Text { get; } = text;

    public HudTypeface Typeface { get; } = typeface;

    public float Size { get; } = size;

    public SKColor Color { get; } = color;

    public float Gap { get; init; }

    public float MaxWidth { get; init; } = float.MaxValue;
}
