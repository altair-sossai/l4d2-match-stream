using System.Globalization;
using L4D2MatchStream.Hud.Models;

namespace L4D2MatchStream.Hud;

// The band behind everything at the top: lower under each team, and rounded towards the match in the middle.
public class HudStrip(HudCanvas canvas, float width)
{
    private const float MiddleHeight = 155;
    private const float TeamHeight = 257;
    private const float TeamWidth = 444;
    private const float RightTeamWidth = 414;
    private const float Curve = TeamHeight - MiddleHeight;

    public void Draw(HudState state)
    {
        var rightTeam = width - RightTeamWidth;
        var rightHeight = TeamHeight + Math.Max(state.InfectedRows.Count - AppConsts.HudTeamSize, 0) * HudRow.Height * HudRow.Zoom;

        var outline = string.Create(
            CultureInfo.InvariantCulture,
            $"M0 0H{width}V{rightHeight}H{rightTeam}V{TeamHeight}A{Curve} {Curve} 0 0 0 {rightTeam - Curve} {MiddleHeight}H{TeamWidth + Curve}A{Curve} {Curve} 0 0 0 {TeamWidth} {TeamHeight}H0Z");

        canvas.Shape(outline, HudColors.Panel);
    }
}
