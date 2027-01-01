using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudRow(HudCanvas canvas, SKRect area)
{
    public const float Zoom = 1.2f;
    public const float Top = 7;
    public const float Height = 50;
    public const float NameMiddle = 15.5f;
    public const float BarMiddle = BarTop + BarHeight / 2;
    public const float StatusSize = 18;

    private const float BarTop = 28;
    private const float BarHeight = 18;
    private const float FaceLeft = 11;
    private const float FaceTop = 2;
    private const float FaceSize = 46;
    private const float NameSize = 25;
    private const float NameGap = 8;
    private const float BarBorder = 1;

    public static readonly SKPoint Head = new(0.5f, 0.1f);
    public static readonly SKPoint Center = new(0.5f, 0.5f);

    public SKRect Area { get; } = area;

    public void Face(string format, string name, SKPoint focus, SKColorFilter? filter)
    {
        var face = SKRect.Create(Area.Left + FaceLeft, Area.Top + FaceTop, FaceSize, FaceSize);

        canvas.Rectangle(face, HudColors.Border);
        canvas.Face(format, name, SKRect.Inflate(face, -BarBorder, -BarBorder), focus, filter);
    }

    public void Name(string name, float left, float right, SKColor color, SKColor shadow)
    {
        // Some alphabets and symbols have letters that would go down over the bar and the next player.
        canvas.ClipTo(SKRect.Create(Area.Left, Area.Top, Area.Width, BarTop));
        canvas.Text(Area.Left + left, Area.Top + NameMiddle, new HudText(name, NameSize, color)
        {
            MaxWidth = right - left - NameGap,
            Shadow = shadow
        });
        canvas.Restore();
    }

    public HudHealthBar HealthBar(float left, float width)
    {
        return new HudHealthBar(canvas, SKRect.Create(Area.Left + left, Area.Top + BarTop, width, BarHeight), StatusSize);
    }
}
