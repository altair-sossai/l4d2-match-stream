using System.Globalization;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudInfectedTeam(HudCanvas canvas, float width)
{
    private const float Width = 405;
    private const float TextLeft = 61;
    private const float DamageRight = 150;
    private const float DamageMiddle = 37.5f;
    private const float DamageSize = 21;
    private const float BarLeft = 160;
    private const float BarWidth = 174;
    private const float BarRight = BarLeft + BarWidth;
    private const float ControlTop = 46;
    private const float ControlHeight = 4;
    private const float SpawnSize = 24;
    private const float PingLeft = 370;

    private static readonly SKPoint Center = new(0.5f, 0.5f);

    public static string AssetOf(InfectedClass kind)
    {
        return kind.ToString().ToLowerInvariant();
    }

    public void Draw(HudState state)
    {
        canvas.Zoom(HudRow.Zoom, width);

        for (var index = 0; index < state.InfectedRows.Count; index++)
        {
            var row = new HudRow(canvas, SKRect.Create(width - Width, HudRow.Top + index * HudRow.Height, Width, HudRow.Height));
            var infected = state.InfectedRows[index];

            DrawInfected(row, infected);

            if (infected.Id == state.Match.WatchedPlayer)
                row.Outline();
        }

        canvas.Restore();
    }

    private void DrawInfected(HudRow row, HudInfected infected)
    {
        var isDead = infected.State == InfectedState.Dead;
        var isGhost = infected.State == InfectedState.Ghost;
        var area = row.Area;

        using var filter = isDead ? HudFilters.Gray(0.45f) : isGhost ? HudFilters.Gray(0.85f) : null;

        row.Face(AppConsts.HudInfectedAsset, isDead ? AppConsts.HudUnknownFace : AssetOf(infected.Class), Center, filter);
        row.Ping(PingLeft, infected.Ping);

        canvas.Text(area.Left + TextLeft, area.Top + DamageMiddle, new HudText("DMG", DamageSize, HudColors.Damage));
        canvas.TextFromTheRight(area.Left + DamageRight, area.Top + DamageMiddle, new HudText(infected.Damage.ToString("N0", CultureInfo.InvariantCulture), DamageSize, HudColors.Damage));

        var status = Status(infected);
        var middle = isDead ? HudRow.Height / 2 : HudRow.NameMiddle;

        canvas.TextFromTheRight(area.Left + BarRight, area.Top + middle, status);
        row.Name(infected.IsBot ? "Bot" : infected.Name, TextLeft, BarRight - canvas.Width(status), isDead ? HudColors.DeadText : HudColors.Text, HudColors.Shadow);

        if (isDead)
            return;

        var share = infected.FullHealth > 0 ? (float)infected.Health / infected.FullHealth : 0;

        row.Health(BarLeft, BarWidth, infected.Health, share, 0, isGhost ? HudColors.Ghost : HudColors.Hurt);

        if (!HasControl(infected))
            return;

        var control = SKRect.Create(area.Left + BarLeft, area.Top + ControlTop, BarWidth, ControlHeight);

        canvas.Rectangle(control, HudColors.Bar);
        canvas.Rectangle(SKRect.Create(control.Left, control.Top, control.Width * Math.Clamp(infected.Control / 100f, 0, 1), control.Height), HudColors.Warning);
    }

    private static HudText Status(HudInfected infected)
    {
        if (infected.State == InfectedState.Dead)
            return new HudText(infected.SpawnWait > 0 ? string.Create(CultureInfo.InvariantCulture, $"SPAWNING {infected.SpawnWait}") : "SPAWNING", SpawnSize, HudColors.SoftText);

        if (infected.State == InfectedState.Ghost)
            return new HudText("GHOST", HudRow.StatusSize, HudColors.Text);

        if (HasControl(infected))
            return new HudText(string.Create(CultureInfo.InvariantCulture, $"CONTROL {infected.Control}%"), HudRow.StatusSize, HudColors.Warning);

        return new HudText(infected.AbilityWait > 0 ? string.Create(CultureInfo.InvariantCulture, $"ABILITY {infected.AbilityWait}") : string.Empty, HudRow.StatusSize, HudColors.Text);
    }

    private static bool HasControl(HudInfected infected)
    {
        return infected is { Class: InfectedClass.Tank, State: InfectedState.Up, IsBot: false, Control: >= 0 };
    }
}
