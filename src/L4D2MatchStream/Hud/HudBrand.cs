using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudBrand(HudCanvas canvas)
{
    private const float Height = 50;
    private const float Margin = 16;
    private const float Size = 28;
    private const float Top = AppConsts.HudDesignHeight - Margin - Height;

    public void Draw(string brand)
    {
        if (brand.Length == 0)
            return;

        HudText[] texts =
        [
            new("L", Size, HudColors.SoftText),
            new("4", Size, HudColors.Highlight),
            new("D", Size, HudColors.SoftText),
            new("2", Size, HudColors.Highlight),
            new("  " + brand, Size, HudColors.SoftText)
        ];

        canvas.Rectangle(SKRect.Create(Margin, Top, canvas.Width(texts) + Margin * 2, Height), HudColors.Panel);
        canvas.Text(Margin * 2, Top + Height / 2, texts);
    }
}
