using System.Globalization;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudScoreboard(HudCanvas canvas, float width)
{
    private const float SurvivorsLeft = 417;
    private const float SurvivorsWidth = 332;
    private const float SurvivorsRight = SurvivorsLeft + SurvivorsWidth;
    private const float SurvivorsMiddle = 37;
    private const float SurvivorsSize = 38;
    private const float DistanceMiddle = 68;
    private const float DistanceSize = 25;
    private const float TrackHeight = 7;
    private const float TrackMiddle = 105.5f;
    private const float PinSize = 30;
    private const float PinBorder = 3;
    private const float PositionSize = 18;
    private const float PositionBorder = 5;
    private const float InfectedFromTheRight = 729;
    private const float InfectedTitleMiddle = 45;
    private const float InfectedTitleSize = 45;
    private const float InfectedMiddle = 110;
    private const float InfectedSize = 82;
    private const float FactsMiddle = 78;
    private const float FactsWidth = 275;
    private const float FactSize = 25;
    private const float BonusSize = 40;
    private const float LineHeight = 1.25f;

    private static readonly SKPoint Center = new(0.5f, 0.5f);

    public void Draw(HudState state)
    {
        var infected = width - InfectedFromTheRight;

        canvas.Text(infected, InfectedTitleMiddle, new HudText("INFECTED:", InfectedTitleSize, HudColors.Text));
        canvas.Text(infected, InfectedMiddle, new HudText(Number(state.Match.InfectedScore), InfectedSize, HudColors.Text));

        DrawFacts(state);

        canvas.Zoom(HudRow.Zoom, 0);

        DrawSurvivors(state.Match);
        DrawTrack(state.Match, state.Tank);

        canvas.Restore();
    }

    private void DrawSurvivors(HudMatch match)
    {
        canvas.Text(SurvivorsLeft, SurvivorsMiddle, new HudText("SURVIVORS:", SurvivorsSize, HudColors.Text));
        canvas.TextFromTheRight(SurvivorsRight, SurvivorsMiddle, new HudText(Number(match.SurvivorScore), SurvivorsSize, HudColors.Text));

        if (match.FullDistance <= 0)
            return;

        canvas.Text(SurvivorsLeft, DistanceMiddle, new HudText("DISTANCE POINTS:", DistanceSize, HudColors.Text));
        canvas.TextFromTheRight(SurvivorsRight, DistanceMiddle, new HudText($"{Number(match.Distance)} / {Number(match.FullDistance)}", DistanceSize, HudColors.Text));
    }

    private void DrawFacts(HudState state)
    {
        var match = state.Match;
        var missing = match.InfectedScore - match.SurvivorScore;
        var round = string.Create(CultureInfo.InvariantCulture, $"MAP {match.Chapter} / {match.Chapters} - ROUND {match.Half}");

        List<HudText[]> lines = [[new HudText(round, FactSize, HudColors.SoftText)]];

        if (match.FullBonus > 0)
            lines.Add([new HudText("BONUS: ", BonusSize, HudColors.Text), new HudText(Number(match.Bonus), BonusSize, HudColors.Highlight)]);

        if (match.Half == 2 && missing >= 0)
            lines.Add([new HudText("SURVIVORS NEED ", FactSize, HudColors.Text), new HudText(Number(missing + 1), FactSize, HudColors.Highlight)]);
        else if (match.Half == 2)
            lines.Add([new HudText("SURVIVORS LEAD BY ", FactSize, HudColors.Text), new HudText(Number(-missing), FactSize, HudColors.Highlight)]);

        var tank = Tank(state);

        if (tank.Length > 0)
            lines.Add(tank);

        var center = (SurvivorsRight * HudRow.Zoom + width - InfectedFromTheRight) / 2;
        var top = FactsMiddle - lines.Sum(line => line[0].Size) * LineHeight / 2;

        foreach (var line in lines)
        {
            var height = line[0].Size * LineHeight;

            canvas.TextInTheMiddle(center, top + height / 2, line);

            top += height;
        }
    }

    private HudText[] Tank(HudState state)
    {
        if (state.Tank is not null)
        {
            var control = state.Tank.IsBot ? "TANK: BOT" : state.Match.TankControl == 1 ? "TANK: 1ST CONTROL" : state.Match.TankControl > 1 ? "TANK: 2ND CONTROL" : string.Empty;

            return control.Length > 0 ? [new HudText(control, FactSize, HudColors.SoftText)] : [];
        }

        var plan = state.Match.Tank switch
        {
            TankPlan.Flow => "NEXT TANK",
            TankPlan.Static => "STATIC TANK",
            TankPlan.Event => "EVENT TANK",
            _ => string.Empty
        };

        if (plan.Length == 0 || state.Match.Tank == TankPlan.Flow && state.NextTank.Length == 0)
            return [];

        if (state.NextTank.Length == 0)
            return [new HudText(plan, FactSize, HudColors.SoftText)];

        var label = new HudText(plan + ": ", FactSize, HudColors.SoftText);

        return
        [
            label,
            new HudText(state.NextTank, FactSize, HudColors.Text)
            {
                MaxWidth = FactsWidth - canvas.Width(label)
            }
        ];
    }

    private void DrawTrack(HudMatch match, HudInfected? tank)
    {
        var current = SurvivorsLeft + SurvivorsWidth * match.Progress / 100;
        var hasTankPin = match.Tank is TankPlan.Flow or TankPlan.Gone && match.TankAt > 0;

        canvas.Rectangle(SKRect.Create(SurvivorsLeft, TrackMiddle - TrackHeight / 2, SurvivorsWidth, TrackHeight), HudColors.Track);
        canvas.Rectangle(SKRect.Create(SurvivorsLeft, TrackMiddle - TrackHeight / 2, current - SurvivorsLeft, TrackHeight), HudColors.Progress);

        if (match.WitchAt > 0)
            DrawPin(InfectedClass.Witch, SurvivorsLeft + SurvivorsWidth * match.WitchAt / 100, match.Progress > match.WitchAt);

        if (hasTankPin)
            DrawPin(InfectedClass.Tank, SurvivorsLeft + SurvivorsWidth * match.TankAt / 100, match.Progress > match.TankAt && tank is null);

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
        canvas.Face(AppConsts.HudInfectedAsset, HudInfectedTeam.AssetOf(kind), Square(position, PinSize - PinBorder * 2), Center, filter);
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
