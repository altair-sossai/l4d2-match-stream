using System.Globalization;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudSurvivorTeam(HudCanvas canvas)
{
    private const float Width = 407;
    private const float TextLeft = 63;
    private const float BarWidth = 177;
    private const float BarRight = TextLeft + BarWidth;
    private const float ItemsRight = 360;
    private const float PrimaryMiddle = 14;
    private const float KitMiddle = 36;
    private const float ItemGap = 7;
    private const float PingLeft = 372;
    private const float FullHealth = 100;
    private const float FullHealthDown = 300;

    private static readonly SKSize PrimaryLimit = new(90, 20);
    private static readonly SKSize ItemLimit = new(32, 20);
    private static readonly SKPoint Head = new(0.5f, 0.1f);

    public void Draw(HudState state)
    {
        canvas.Zoom(HudRow.Zoom, 0);

        for (var index = 0; index < state.Survivors.Count; index++)
        {
            var row = new HudRow(canvas, SKRect.Create(0, HudRow.Top + index * HudRow.Height, Width, HudRow.Height));

            DrawSurvivor(row, state.Survivors[index]);
        }

        // Over the rows, so that the next one does not cover a part of it.
        for (var index = 0; index < state.Survivors.Count; index++)
        {
            if (state.Survivors[index].Id == state.Match.WatchedPlayer)
                new HudRow(canvas, SKRect.Create(0, HudRow.Top + index * HudRow.Height, Width, HudRow.Height)).Outline();
        }

        canvas.Restore();
    }

    private void DrawSurvivor(HudRow row, HudSurvivor survivor)
    {
        var isDead = survivor.State == SurvivorState.Dead;
        var isDown = survivor.State is SurvivorState.Down or SurvivorState.Hanging;
        var isLastLife = survivor.IsOnLastLife && survivor.State == SurvivorState.Up;
        var text = isLastLife ? HudColors.LastLifeText : isDead ? HudColors.DeadText : HudColors.Text;
        var shadow = isLastLife ? SKColors.Transparent : HudColors.Shadow;
        var area = row.Area;

        using var filter = isDead ? HudFilters.Gray(0.45f) : isLastLife ? HudFilters.Gray(1.1f) : null;

        if (isLastLife)
            canvas.Gradient(area, new SKPoint(area.Left, 0), new SKPoint(area.Right, 0), HudColors.LastLifeLeft, HudColors.LastLifeRight);
        else if (isDown)
            canvas.Rectangle(area, HudColors.Down);

        row.Face(AppConsts.HudSurvivorAsset, survivor.Character, Head, filter);
        row.Ping(PingLeft, survivor.Ping);

        var falls = survivor is { State: SurvivorState.Up, IsOnLastLife: false, Falls: > 0 } ? string.Create(CultureInfo.InvariantCulture, $"{survivor.Falls} DOWN") : string.Empty;
        var fallsText = new HudText(falls, HudRow.StatusSize, HudColors.Warning);

        canvas.TextFromTheRight(area.Left + BarRight, area.Top + HudRow.NameMiddle, fallsText);
        row.Name(survivor.Name, TextLeft, BarRight - canvas.Width(fallsText), text, shadow);

        if (isDead)
        {
            canvas.Text(area.Left + TextLeft, area.Top + HudRow.BarMiddle, new HudText("DEAD", HudRow.StatusSize, text));

            return;
        }

        var health = survivor.Health + survivor.HealthBuffer;
        var full = isDown ? FullHealthDown : FullHealth;
        var color = isLastLife ? HudColors.LastLifeBar : isDown ? HudColors.Hurt : HealthColor(health);

        row.Health(TextLeft, BarWidth, health, survivor.Health / full, survivor.HealthBuffer / full, color);
        canvas.IconFromTheRight(survivor.Primary, area.Left + ItemsRight, area.Top + PrimaryMiddle, PrimaryLimit, text);

        if (!isDown)
        {
            DrawKit(survivor, area, text);

            return;
        }

        var down = survivor.State == SurvivorState.Hanging ? "HANGING" : survivor.Falls == 0 ? "1ST DOWN" : "2ND DOWN";

        canvas.TextFromTheRight(area.Left + ItemsRight, area.Top + HudRow.BarMiddle, new HudText(down, HudRow.StatusSize, text));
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

    private static SKColor HealthColor(int health)
    {
        if (health >= 40)
            return HudColors.Healthy;

        return health >= 25 ? HudColors.Warning : HudColors.Hurt;
    }
}
