using System.Globalization;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

// The player the camera follows, at the bottom of the video: the picture in the middle, the health on the left, and the weapons or the damage on the right.
public class HudWatchedPlayer(HudCanvas canvas, float width)
{
    private const float Bottom = AppConsts.HudDesignHeight;
    private const float StripWidth = 1160;
    private const float StripHeight = 106;
    private const float StripTop = Bottom - StripHeight;
    private const float Curve = 80;
    private const float FaceSize = 140;
    private const float FaceTop = Bottom - 150;
    private const float FaceBorder = 3;
    private const float FaceGap = 16;
    private const float SideWidth = 398;
    private const float NameMiddle = StripTop + 32;
    private const float NameSize = 36;
    private const float StatusSize = 22;
    private const float StatusGap = 12;
    private const float BarTop = StripTop + 58;
    private const float BarHeight = 30;
    private const float ThinTop = BarTop + BarHeight;
    private const float ThinHeight = 7;
    private const float NumberSize = 24;
    private const float FirstLineMiddle = StripTop + 31;
    private const float SecondLineMiddle = StripTop + 75;
    private const float FactSize = 30;
    private const float ItemGap = 22;
    private const float PingMiddle = StripTop + 28;
    private const float PingBottom = PingMiddle + 14;
    private const float PingBarWidth = 6;
    private const float PingBarDistance = 9;
    private const float PingGap = 8;
    private const byte PingOffAlpha = 72;

    private static readonly float[] PingBarHeights = [9, 15, 22, 28];
    // The most milliseconds that still keep the second, the third and the fourth bar.
    private static readonly int[] PingLimits = [150, 100, 60];
    private static readonly SKSize ItemLimit = new(138, 41);

    private readonly float center = width / 2;

    private float FaceLeft => center - FaceSize / 2;

    private float NameRight => FaceLeft - FaceGap;

    private float FactsLeft => FaceLeft + FaceSize + FaceGap;

    private float FactsRight => FactsLeft + SideWidth;

    private SKRect Bar => SKRect.Create(NameRight - SideWidth, BarTop, SideWidth, BarHeight);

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
            canvas.Shape(Strip(), HudColors.LastLifeLeft, HudColors.LastLifeRight);
        }
        else
        {
            canvas.Shape(Strip(), HudColors.Panel);

            if (survivor.IsDown)
                canvas.Shape(Strip(), HudColors.Down);
        }

        DrawFace(AppConsts.HudSurvivorAsset, survivor.Character, HudRow.Head, filter);
        DrawName(survivor.Name, new HudText(survivor.Status, StatusSize, survivor.IsDown ? text : HudColors.Warning), text, shadow);
        DrawPing(survivor.Ping, text, shadow);

        new HudHealthBar(canvas, Bar, NumberSize).Draw(survivor);

        canvas.Icon(survivor.Primary, FactsLeft, FirstLineMiddle, ItemLimit, text);

        var left = FactsLeft;

        foreach (var item in survivor.Kit)
        {
            var itemWidth = canvas.Icon(item, left, SecondLineMiddle, ItemLimit, text);

            if (itemWidth > 0)
                left += itemWidth + ItemGap;
        }
    }

    private void DrawInfected(HudInfected infected)
    {
        var bar = new HudHealthBar(canvas, Bar, NumberSize);
        var damage = infected.Damage.ToString("N0", CultureInfo.InvariantCulture);

        using var filter = infected.IsGhost ? HudFilters.Gray(0.85f) : null;

        canvas.Shape(Strip(), HudColors.Panel);

        DrawFace(AppConsts.HudInfectedAsset, infected.Asset, HudRow.Center, filter);
        DrawName(infected.ShownName, new HudText(string.Empty, StatusSize, HudColors.Text), HudColors.Text, HudColors.Shadow);
        DrawPing(infected.Ping, HudColors.Text, HudColors.Shadow);

        bar.Draw(infected);

        if (infected.HasControl)
            bar.DrawControl(infected, ThinTop, ThinHeight);

        if (infected.IsRecharging)
            bar.DrawRecharge(infected, ThinTop, ThinHeight);

        canvas.Text(FactsLeft, FirstLineMiddle, new HudText("DMG " + damage, FactSize, HudColors.Damage));
        canvas.Text(FactsLeft, SecondLineMiddle, new HudText(infected.Status, FactSize, infected.HasControl ? HudColors.Warning : HudColors.Text));
    }

    private void DrawFace(string format, string name, SKPoint focus, SKColorFilter? filter)
    {
        var face = SKRect.Create(FaceLeft, FaceTop, FaceSize, FaceSize);

        canvas.Rectangle(face, HudColors.Border);
        canvas.Face(format, name, SKRect.Inflate(face, -FaceBorder, -FaceBorder), focus, filter);
    }

    private void DrawName(string name, HudText status, SKColor color, SKColor shadow)
    {
        var statusWidth = canvas.Width(status);

        var text = new HudText(name, NameSize, color)
        {
            MaxWidth = SideWidth - (statusWidth > 0 ? statusWidth + StatusGap : 0),
            Shadow = shadow
        };

        // Some alphabets and symbols have letters that would go down over the bar.
        canvas.ClipTo(SKRect.Create(Bar.Left, StripTop, SideWidth, BarTop - StripTop));
        canvas.TextFromTheRight(NameRight, NameMiddle, text);
        canvas.TextFromTheRight(NameRight - canvas.Width(text) - StatusGap, NameMiddle, status);
        canvas.Restore();
    }

    private void DrawPing(int ping, SKColor color, SKColor shadow)
    {
        if (ping == AppConsts.HudUnknownPing)
            return;

        var text = new HudText(string.Create(CultureInfo.InvariantCulture, $"{ping} ms"), StatusSize, color)
        {
            Shadow = shadow
        };

        var bars = 1 + PingLimits.Count(limit => ping <= limit);
        var left = FactsRight - canvas.Width(text) - PingGap - PingBarHeights.Length * PingBarDistance;

        canvas.TextFromTheRight(FactsRight, PingMiddle, text);

        for (var index = 0; index < PingBarHeights.Length; index++)
        {
            var height = PingBarHeights[index];
            var bar = SKRect.Create(left + index * PingBarDistance, PingBottom - height, PingBarWidth, height);

            canvas.Rectangle(bar, index < bars ? HudColors.Ping : HudColors.Ping.WithAlpha(PingOffAlpha));
        }
    }

    private string Strip()
    {
        var left = center - StripWidth / 2;
        var right = center + StripWidth / 2;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"M{left} {Bottom}A{Curve} {StripHeight} 0 0 0 {left + Curve} {StripTop}H{right - Curve}A{Curve} {StripHeight} 0 0 0 {right} {Bottom}Z");
    }
}
