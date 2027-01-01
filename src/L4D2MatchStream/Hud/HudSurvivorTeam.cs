using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudSurvivorTeam(HudCanvas canvas)
{
    private const float Width = 370;
    private const float TextLeft = 63;
    private const float BarWidth = 177;
    private const float BarRight = TextLeft + BarWidth;
    private const float ItemsRight = 360;
    private const float PrimaryMiddle = 14;
    private const float KitMiddle = 36;
    private const float ItemGap = 7;

    private static readonly SKSize PrimaryLimit = new(90, 20);
    private static readonly SKSize ItemLimit = new(32, 20);

    public void Draw(HudState state)
    {
        canvas.Zoom(HudRow.Zoom, 0);

        for (var index = 0; index < state.Survivors.Count; index++)
        {
            var row = new HudRow(canvas, SKRect.Create(0, HudRow.Top + index * HudRow.Height, Width, HudRow.Height));

            DrawSurvivor(row, state.Survivors[index]);
        }

        canvas.Restore();
    }

    private void DrawSurvivor(HudRow row, HudSurvivor survivor)
    {
        var text = survivor.IsBlackAndWhite ? HudColors.LastLifeText : survivor.IsDead ? HudColors.DeadText : HudColors.Text;
        var shadow = survivor.IsBlackAndWhite ? SKColors.Transparent : HudColors.Shadow;
        var area = row.Area;

        using var filter = survivor.IsDead ? HudFilters.Dead() : survivor.IsBlackAndWhite ? HudFilters.LastLife() : null;

        if (survivor.IsBlackAndWhite)
            canvas.Gradient(area, new SKPoint(area.Left, 0), new SKPoint(area.Right, 0), HudColors.LastLifeLeft, HudColors.LastLifeRight);
        else if (survivor.IsDown)
            canvas.Rectangle(area, HudColors.Down);

        row.Face(AppConsts.HudSurvivorAsset, survivor.Character, HudRow.Head, filter);

        var falls = new HudText(survivor.IsDown ? string.Empty : survivor.Status, HudRow.StatusSize, HudColors.Warning);

        canvas.TextFromTheRight(area.Left + BarRight, area.Top + HudRow.NameMiddle, falls);
        row.Name(survivor.Name, TextLeft, BarRight - canvas.Width(falls), text, shadow);

        if (survivor.IsDead)
        {
            canvas.Text(area.Left + TextLeft, area.Top + HudRow.BarMiddle, new HudText("DEAD", HudRow.StatusSize, text));

            return;
        }

        var bar = row.HealthBar(TextLeft, BarWidth);

        bar.Draw(survivor);
        canvas.IconFromTheRight(survivor.Primary, area.Left + ItemsRight, area.Top + PrimaryMiddle, PrimaryLimit, text);

        if (survivor.IsDown)
            canvas.TextFromTheRight(area.Left + ItemsRight, area.Top + HudRow.BarMiddle, new HudText(survivor.Status, HudRow.StatusSize, text));
        else
            DrawKit(survivor, area, text);
    }

    private void DrawKit(HudSurvivor survivor, SKRect area, SKColor color)
    {
        var right = area.Left + ItemsRight;

        foreach (var item in survivor.Kit.Reverse())
        {
            var itemWidth = canvas.IconFromTheRight(item, right, area.Top + KitMiddle, ItemLimit, color);

            if (itemWidth > 0)
                right -= itemWidth + ItemGap;
        }
    }
}
