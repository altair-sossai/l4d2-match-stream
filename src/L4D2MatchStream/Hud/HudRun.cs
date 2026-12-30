using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudRun
{
    public HudRun(string text, SKTypeface typeface, float size)
    {
        using var font = HudCanvas.Font(typeface, size);

        Text = text;
        Typeface = typeface;
        Width = font.MeasureText(text);
    }

    public string Text { get; }

    public SKTypeface Typeface { get; }

    public float Width { get; }
}
