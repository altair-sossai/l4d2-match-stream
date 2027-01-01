using L4D2MatchStream.Extensions;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudHealthBar(HudCanvas canvas, SKRect area, float numberSize)
{
    private const float Border = 1;
    private const int Healthy = 40;
    private const int Hurt = 25;

    public void Draw(HudSurvivor survivor)
    {
        var share = survivor.Health / survivor.FullHealth;
        var bufferShare = survivor.HealthBuffer / survivor.FullHealth;

        Draw(survivor.TotalHealth, share, bufferShare, Color(survivor));
    }

    public void Draw(HudInfected infected)
    {
        var share = infected.FullHealth > 0 ? (float)infected.Health / infected.FullHealth : 0;

        Draw(infected.Health, share, 0, infected.IsGhost ? HudColors.Ghost : HudColors.Hurt);
    }

    // Under the health: how much of the control is left to the player who drives a Tank, or the wait of the others to use the ability again.
    public void DrawThin(HudInfected infected, float top, float height)
    {
        if (infected.HasControl)
            DrawThin(infected.Control / 100f, top, height, HudColors.Warning);
        else if (infected.IsRecharging)
            DrawThin(infected.RechargeShare, top, height, HudColors.Recharge);
    }

    private void DrawThin(float share, float top, float height, SKColor color)
    {
        canvas.Rectangle(SKRect.Create(area.Left, top, area.Width, height), HudColors.Bar);
        canvas.Rectangle(SKRect.Create(area.Left, top, area.Width * Math.Clamp(share, 0, 1), height), color);
    }

    private void Draw(int health, float share, float bufferShare, SKColor color)
    {
        var inside = SKRect.Inflate(area, -Border, -Border);
        var filled = inside.Width * Math.Clamp(share, 0, 1);
        var buffer = Math.Min(inside.Width * Math.Max(bufferShare, 0), inside.Width - filled);

        canvas.Rectangle(area, HudColors.Bar);
        canvas.Rectangle(SKRect.Create(inside.Left, inside.Top, filled, inside.Height), color);
        canvas.Rectangle(SKRect.Create(inside.Left + filled, inside.Top, buffer, inside.Height), color.WithAlpha(128));
        canvas.TextInTheMiddle(area.MidX, area.MidY, new HudText(health.WithThousandsSeparator(), numberSize, HudColors.Text)
        {
            Shadow = SKColors.Black
        });
    }

    // As in the game, the health of the pills and of the adrenaline does not count for the color.
    private static SKColor Color(HudSurvivor survivor)
    {
        if (survivor.IsBlackAndWhite)
            return HudColors.LastLifeBar;

        if (survivor.IsDown || survivor.Health < Hurt)
            return HudColors.Hurt;

        return survivor.Health < Healthy ? HudColors.Warning : HudColors.Healthy;
    }
}
