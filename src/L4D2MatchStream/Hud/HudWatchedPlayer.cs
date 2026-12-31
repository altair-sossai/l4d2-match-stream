using System.Globalization;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

// The player the camera follows, at the bottom of the video: the picture on the left, and on its side the name with the weapons or the damage over the health.
public class HudWatchedPlayer(HudCanvas canvas, float width)
{
    private const float Width = 760;
    private const float Height = 84;
    private const float Margin = 16;
    private const float Top = AppConsts.HudDesignHeight - Margin - Height;
    private const float Padding = 14;
    private const float FaceBorder = 2;
    private const float LineMiddle = Top + 26;
    private const float NameSize = 30;
    private const float StatusSize = 20;
    private const float StatusGap = 12;
    private const float FactSize = 28;
    private const float FactGap = 24;
    private const float ItemGap = 18;
    private const float BarTop = Top + 49;
    private const float BarHeight = 24;
    private const float BarMiddle = BarTop + BarHeight / 2;
    private const float ThinTop = BarTop + BarHeight;
    private const float ThinHeight = 5;
    private const float NumberSize = 21;
    private const float PingWidth = 118;
    private const float PingSize = 21;
    private const float PingBottom = BarMiddle + 11;
    private const float PingBarWidth = 5.5f;
    private const float PingBarDistance = 8.5f;
    private const float PingGap = 8;
    private const byte PingOffAlpha = 72;

    private static readonly float[] PingBarHeights = [8, 13, 19, 24];
    // The most milliseconds that still keep the second, the third and the fourth bar.
    private static readonly int[] PingLimits = [150, 100, 60];
    private static readonly SKSize ItemLimit = new(102, 32);

    private readonly SKRect panel = SKRect.Create((width - Width) / 2, Top, Width, Height);

    private float Left => panel.Left + Height + Padding;

    private float Right => panel.Right - Padding;

    private SKRect Bar => SKRect.Create(Left, BarTop, Right - PingWidth - Left, BarHeight);

    public void Draw(HudState state)
    {
        var survivor = state.Survivors.FirstOrDefault(survivor => survivor.Id == state.Match.WatchedPlayer);
        var infected = state.InfectedRows.FirstOrDefault(infected => infected.Id == state.Match.WatchedPlayer);

        if (survivor is { IsDead: false })
            DrawSurvivor(survivor);
        else if (infected is { IsDead: false })
            DrawInfected(infected);
    }

    private void DrawSurvivor(HudSurvivor survivor)
    {
        var text = survivor.IsBlackAndWhite ? HudColors.LastLifeText : HudColors.Text;
        var shadow = survivor.IsBlackAndWhite ? SKColors.Transparent : HudColors.Shadow;

        using var filter = survivor.IsBlackAndWhite ? HudFilters.Gray(1.1f) : null;

        if (survivor.IsBlackAndWhite)
        {
            canvas.Gradient(panel, new SKPoint(panel.Left, 0), new SKPoint(panel.Right, 0), HudColors.LastLifeLeft, HudColors.LastLifeRight);
        }
        else
        {
            canvas.Rectangle(panel, HudColors.Panel);

            if (survivor.IsDown)
                canvas.Rectangle(panel, HudColors.Down);
        }

        var right = Right;

        foreach (var item in survivor.Kit.Reverse().Append(survivor.Primary))
        {
            var itemWidth = canvas.IconFromTheRight(item, right, LineMiddle, ItemLimit, text);

            if (itemWidth > 0)
                right -= itemWidth + ItemGap;
        }

        DrawFace(AppConsts.HudSurvivorAsset, survivor.Character, HudRow.Head, filter);
        DrawName(survivor.Name, new HudText(survivor.Status, StatusSize, survivor.IsDown ? text : HudColors.Warning), right, text, shadow);
        DrawPing(survivor.Ping, text, shadow);

        new HudHealthBar(canvas, Bar, NumberSize).Draw(survivor);
    }

    private void DrawInfected(HudInfected infected)
    {
        var bar = new HudHealthBar(canvas, Bar, NumberSize);
        var status = new HudText(infected.Status, FactSize, infected.HasControl ? HudColors.Warning : HudColors.Text);
        var damage = new HudText("DMG " + infected.Damage.ToString("N0", CultureInfo.InvariantCulture), FactSize, HudColors.Damage);
        var statusWidth = canvas.Width(status);
        var damageRight = statusWidth > 0 ? Right - statusWidth - FactGap : Right;

        using var filter = infected.IsGhost ? HudFilters.Ghost() : null;

        canvas.Rectangle(panel, HudColors.Panel);
        canvas.TextFromTheRight(Right, LineMiddle, status);
        canvas.TextFromTheRight(damageRight, LineMiddle, damage);

        DrawFace(AppConsts.HudInfectedAsset, infected.Asset, HudRow.Center, filter);
        DrawName(infected.ShownName, new HudText(string.Empty, StatusSize, HudColors.Text), damageRight - canvas.Width(damage) - FactGap, HudColors.Text, HudColors.Shadow);
        DrawPing(infected.Ping, HudColors.Text, HudColors.Shadow);

        bar.Draw(infected);

        if (infected.HasControl)
            bar.DrawControl(infected, ThinTop, ThinHeight);

        if (infected.IsRecharging)
            bar.DrawRecharge(infected, ThinTop, ThinHeight);
    }

    private void DrawFace(string format, string name, SKPoint focus, SKColorFilter? filter)
    {
        var face = SKRect.Create(panel.Left, panel.Top, Height, Height);

        canvas.Rectangle(face, HudColors.Border);
        canvas.Face(format, name, SKRect.Inflate(face, -FaceBorder, -FaceBorder), focus, filter);
    }

    private void DrawName(string name, HudText status, float right, SKColor color, SKColor shadow)
    {
        var statusWidth = canvas.Width(status);

        var text = new HudText(name, NameSize, color)
        {
            MaxWidth = right - Left - (statusWidth > 0 ? statusWidth + StatusGap : 0),
            Shadow = shadow
        };

        // Some alphabets and symbols have letters that would go down over the bar.
        canvas.ClipTo(SKRect.Create(Left, Top, right - Left, BarTop - Top));
        canvas.Text(Left, LineMiddle, text);
        canvas.Text(Left + canvas.Width(text) + StatusGap, LineMiddle, status);
        canvas.Restore();
    }

    private void DrawPing(int ping, SKColor color, SKColor shadow)
    {
        if (ping == AppConsts.HudUnknownPing)
            return;

        var text = new HudText(string.Create(CultureInfo.InvariantCulture, $"{ping} ms"), PingSize, color)
        {
            Shadow = shadow
        };

        var bars = 1 + PingLimits.Count(limit => ping <= limit);
        var left = Right - canvas.Width(text) - PingGap - PingBarHeights.Length * PingBarDistance;

        canvas.TextFromTheRight(Right, BarMiddle, text);

        for (var index = 0; index < PingBarHeights.Length; index++)
        {
            var height = PingBarHeights[index];
            var bar = SKRect.Create(left + index * PingBarDistance, PingBottom - height, PingBarWidth, height);

            canvas.Rectangle(bar, index < bars ? HudColors.Ping : HudColors.Ping.WithAlpha(PingOffAlpha));
        }
    }
}
