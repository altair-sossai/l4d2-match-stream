using System.Globalization;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

// Three blocks between the two teams: the points of the round on the left, the score in the middle, and the way with the bosses on the right.
public class HudScoreboard(HudCanvas canvas, float width)
{
    private const float Margin = 26;
    private const float ScoreHalf = 300;
    private const float ScoreDistance = 135;
    private const float RoundMiddle = 20;
    private const float RoundSize = 24;
    private const float RoundGap = 24;
    private const float TeamMiddle = 51;
    private const float TeamSize = 23;
    private const float ScoreMiddle = 91;
    private const float ScoreSize = 64;
    private const float LineTop = 46;
    private const float LineWidth = 2;
    private const float LineHeight = 68;
    private const float NeedMiddle = 136;
    private const float NeedSize = 24;
    private const float NeedNumberSize = 27;
    private const float DistanceMiddle = 38;
    private const float BonusMiddle = 101;
    private const float PointsSize = 25;
    private const float PointsNumberSize = 31;
    private const float PointsBarTop = 18;
    private const float TrackHeight = 8;
    private const float TrackMiddle = 60;
    private const float PinSize = 42;
    private const float PinBorder = 3;
    private const float PositionSize = 22;
    private const float PositionBorder = 6;
    private const float TankMiddle = 112;
    private const float TankSize = 25;
    private const float TankNameSize = 30;
    private const float TextGap = 11;

    private readonly float center = (HudStrip.TeamWidth + width - HudStrip.RightTeamWidth) / 2;

    private float PointsLeft => HudStrip.TeamWidth + Margin;

    private float PointsRight => center - ScoreHalf;

    private float TrackLeft => center + ScoreHalf;

    private float TrackRight => width - HudStrip.RightTeamWidth - Margin;

    private float TrackWidth => TrackRight - TrackLeft;

    public void Draw(HudState state)
    {
        DrawPoints("DISTANCE", DistanceMiddle, state.Match.Distance, state.Match.FullDistance, HudColors.Progress);
        DrawPoints("BONUS", BonusMiddle, state.Match.Bonus, state.Match.FullBonus, HudColors.Highlight);
        DrawScore(state.Match);
        DrawTrack(state.Match, state.Tank);
        DrawTank(state);
    }

    private void DrawPoints(string label, float middle, int points, int fullPoints, SKColor color)
    {
        if (fullPoints <= 0)
            return;

        var bar = SKRect.Create(PointsLeft, middle + PointsBarTop, PointsRight - PointsLeft, TrackHeight);
        var share = Math.Clamp((float)points / fullPoints, 0, 1);

        canvas.Text(PointsLeft, middle, new HudText(label, PointsSize, HudColors.SoftText));
        canvas.TextFromTheRight(PointsRight, middle, new HudText(Number(points), PointsNumberSize, HudColors.Text), new HudText($" / {Number(fullPoints)}", PointsSize, HudColors.Label));
        canvas.Rectangle(bar, HudColors.Track);
        canvas.Rectangle(SKRect.Create(bar.Left, bar.Top, bar.Width * share, bar.Height), color);
    }

    private void DrawScore(HudMatch match)
    {
        var map = new HudText(string.Create(CultureInfo.InvariantCulture, $"MAP {match.Chapter} / {match.Chapters}"), RoundSize, HudColors.Text);
        var round = new HudText(string.Create(CultureInfo.InvariantCulture, $"ROUND {match.Half}"), RoundSize, HudColors.Label);

        DrawPair(center, RoundMiddle, map, round, RoundGap);
        DrawTeam("SURVIVORS", match.SurvivorScore, center - ScoreDistance);
        DrawTeam("INFECTED", match.InfectedScore, center + ScoreDistance);

        canvas.Rectangle(SKRect.Create(center - LineWidth / 2, LineTop, LineWidth, LineHeight), HudColors.Line);

        if (match.Half != 2)
            return;

        var missing = match.InfectedScore - match.SurvivorScore;
        var label = new HudText(missing >= 0 ? "SURVIVORS NEED" : "SURVIVORS LEAD BY", NeedSize, HudColors.SoftText);
        var number = new HudText(Number(missing >= 0 ? missing + 1 : -missing), NeedNumberSize, HudColors.Highlight);

        DrawPair(center, NeedMiddle, label, number, TextGap);
    }

    private void DrawTeam(string name, int score, float middle)
    {
        canvas.TextInTheMiddle(middle, TeamMiddle, new HudText(name, TeamSize, HudColors.Label));
        canvas.TextInTheMiddle(middle, ScoreMiddle, new HudText(Number(score), ScoreSize, HudColors.Text));
    }

    private void DrawTrack(HudMatch match, HudInfected? tank)
    {
        var current = TrackLeft + TrackWidth * match.Progress / 100;
        var hasTankPin = match.Tank is TankPlan.Flow or TankPlan.Gone && match.TankAt > 0;

        canvas.Rectangle(SKRect.Create(TrackLeft, TrackMiddle - TrackHeight / 2, TrackWidth, TrackHeight), HudColors.Track);
        canvas.Rectangle(SKRect.Create(TrackLeft, TrackMiddle - TrackHeight / 2, current - TrackLeft, TrackHeight), HudColors.Progress);

        if (match.WitchAt > 0)
            DrawPin(InfectedClass.Witch, TrackLeft + TrackWidth * match.WitchAt / 100, match.Progress > match.WitchAt);

        if (hasTankPin)
            DrawPin(InfectedClass.Tank, TrackLeft + TrackWidth * match.TankAt / 100, match.Progress > match.TankAt && tank is null);

        // The Tank that is being fought covers the place where it came from.
        if (tank is not null && hasTankPin && match.Progress == match.TankAt)
            return;

        canvas.Rectangle(Square(current, PositionSize), HudColors.Progress);
        canvas.Rectangle(Square(current, PositionSize - PositionBorder * 2), HudColors.Text);
    }

    private void DrawPin(InfectedClass kind, float position, bool isPast)
    {
        using var filter = isPast ? HudFilters.Gray(0.65f) : null;

        canvas.Rectangle(Square(position, PinSize), isPast ? HudColors.PastBoss : HudColors.Boss);
        canvas.Face(AppConsts.HudInfectedAsset, kind.ToString().ToLowerInvariant(), Square(position, PinSize - PinBorder * 2), HudRow.Center, filter);
    }

    private void DrawTank(HudState state)
    {
        var plan = state.Match.Tank switch
        {
            _ when state.Tank is not null => "TANK",
            TankPlan.Flow => "NEXT TANK",
            TankPlan.Static => "STATIC TANK",
            TankPlan.Event => "EVENT TANK",
            _ => string.Empty
        };

        var name = state.Tank is null ? state.NextTank : Control(state.Tank, state.Match.TankControl);
        var needsName = state.Tank is not null || state.Match.Tank == TankPlan.Flow;

        if (plan.Length == 0 || needsName && name.Length == 0)
            return;

        var middle = (TrackLeft + TrackRight) / 2;
        var label = new HudText(plan, TankSize, HudColors.Label);

        if (name.Length == 0)
        {
            canvas.TextInTheMiddle(middle, TankMiddle, label);

            return;
        }

        var text = new HudText(name, TankNameSize, HudColors.Text)
        {
            MaxWidth = TrackWidth - canvas.Width(label) - TextGap
        };

        DrawPair(middle, TankMiddle, label, text, TextGap);
    }

    private static string Control(HudInfected tank, int control)
    {
        if (tank.IsBot)
            return "BOT";

        return control switch
        {
            <= 0 => string.Empty,
            1 => "1ST CONTROL",
            _ => "2ND CONTROL"
        };
    }

    private void DrawPair(float middle, float line, HudText first, HudText second, float gap)
    {
        var firstWidth = canvas.Width(first);
        var left = middle - (firstWidth + gap + canvas.Width(second)) / 2;

        canvas.Text(left, line, first);
        canvas.Text(left + firstWidth + gap, line, second);
    }

    private static SKRect Square(float position, float size)
    {
        return SKRect.Create(position - size / 2, TrackMiddle - size / 2, size, size);
    }

    private static string Number(int value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
