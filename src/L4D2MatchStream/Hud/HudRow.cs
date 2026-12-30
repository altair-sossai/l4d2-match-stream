using System.Globalization;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudRow(HudCanvas canvas, SKRect area)
{
    public const float Zoom = 1.2f;
    public const float Top = 7;
    public const float Height = 50;
    public const float NameMiddle = 15.5f;
    public const float BarTop = 28;
    public const float BarHeight = 18;
    public const float BarMiddle = BarTop + BarHeight / 2;
    public const float StatusSize = 18;

    private const float FaceLeft = 11;
    private const float FaceTop = 2;
    private const float FaceSize = 46;
    private const float NameSize = 25;
    private const float NameGap = 8;
    private const float BarBorder = 1;
    private const float OutlineWidth = 4;
    private const float PingBottom = 37;
    private const float PingBarWidth = 5.4f;
    private const float PingBarDistance = 7.8f;
    private const byte PingOffAlpha = 64;

    private static readonly float[] PingBarHeights = [9, 15, 21, 27];
    // The most milliseconds that still keep the second, the third and the fourth bar.
    private static readonly int[] PingLimits = [150, 100, 60];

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

    public void Health(float left, float width, int health, float share, float bufferShare, SKColor color)
    {
        var bar = SKRect.Create(Area.Left + left, Area.Top + BarTop, width, BarHeight);
        var inside = SKRect.Inflate(bar, -BarBorder, -BarBorder);
        var filled = inside.Width * Math.Clamp(share, 0, 1);
        var buffer = Math.Min(inside.Width * Math.Max(bufferShare, 0), inside.Width - filled);

        canvas.Rectangle(bar, HudColors.Bar);
        canvas.Rectangle(SKRect.Create(inside.Left, inside.Top, filled, inside.Height), color);
        canvas.Rectangle(SKRect.Create(inside.Left + filled, inside.Top, buffer, inside.Height), color.WithAlpha(128));
        canvas.TextInTheMiddle(bar.MidX, bar.MidY, new HudText(health.ToString("N0", CultureInfo.InvariantCulture), StatusSize, HudColors.Text)
        {
            Shadow = SKColors.Black
        });
    }

    public void Ping(float left, int ping)
    {
        if (ping == AppConsts.HudUnknownPing)
            return;

        var bars = 1 + PingLimits.Count(limit => ping <= limit);

        for (var index = 0; index < PingBarHeights.Length; index++)
        {
            var height = PingBarHeights[index];
            var bar = SKRect.Create(Area.Left + left + index * PingBarDistance, Area.Top + PingBottom - height, PingBarWidth, height);

            canvas.Rectangle(bar, index < bars ? HudColors.Ping : HudColors.Ping.WithAlpha(PingOffAlpha));
        }
    }

    public void Outline()
    {
        canvas.Outline(SKRect.Inflate(Area, -OutlineWidth / 2, 0), OutlineWidth, HudColors.Highlight);
    }
}
