using System.Globalization;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudInfectedTeam(HudCanvas canvas, float width)
{
    private const float Width = 345;
    private const float TextLeft = 61;
    private const float DamageRight = 150;
    private const float DamageMiddle = 37.5f;
    private const float DamageSize = 21;
    private const float BarLeft = 160;
    private const float BarWidth = 174;
    private const float BarRight = BarLeft + BarWidth;
    private const float ThinTop = 46;
    private const float ThinHeight = 4;
    private const float SpawnSize = 24;

    public void Draw(HudState state)
    {
        var rows = state.InfectedRows;

        canvas.Zoom(HudRow.Zoom, width);

        for (var index = 0; index < rows.Count; index++)
        {
            var row = new HudRow(canvas, SKRect.Create(width - Width, HudRow.Top + index * HudRow.Height, Width, HudRow.Height));

            DrawInfected(row, rows[index]);
        }

        canvas.Restore();
    }

    private void DrawInfected(HudRow row, HudInfected infected)
    {
        var area = row.Area;

        using var filter = infected.IsDead ? HudFilters.Gray(0.45f) : infected.IsGhost ? HudFilters.Ghost() : null;

        row.Face(AppConsts.HudInfectedAsset, infected.IsDead ? AppConsts.HudUnknownFace : infected.Asset, HudRow.Center, filter);

        canvas.Text(area.Left + TextLeft, area.Top + DamageMiddle, new HudText("DMG", DamageSize, HudColors.Damage));
        canvas.TextFromTheRight(area.Left + DamageRight, area.Top + DamageMiddle, new HudText(infected.Damage.ToString("N0", CultureInfo.InvariantCulture), DamageSize, HudColors.Damage));

        var color = infected.IsDead ? HudColors.SoftText : infected.HasControl ? HudColors.Warning : HudColors.Text;
        var status = new HudText(infected.Status, infected.IsDead ? SpawnSize : HudRow.StatusSize, color);
        var middle = infected.IsDead ? HudRow.Height / 2 : HudRow.NameMiddle;

        canvas.TextFromTheRight(area.Left + BarRight, area.Top + middle, status);
        row.Name(infected.ShownName, TextLeft, BarRight - canvas.Width(status), infected.IsDead ? HudColors.DeadText : HudColors.Text, HudColors.Shadow);

        if (infected.IsDead)
            return;

        var bar = row.HealthBar(BarLeft, BarWidth);

        bar.Draw(infected);

        if (infected.HasControl)
            bar.DrawControl(infected, area.Top + ThinTop, ThinHeight);

        if (infected.IsRecharging)
            bar.DrawRecharge(infected, area.Top + ThinTop, ThinHeight);
    }
}
