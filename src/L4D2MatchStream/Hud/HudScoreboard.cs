using System.Globalization;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudScoreboard(HudCanvas canvas, float width)
{
    private const float Top = 20;
    private const float Width = 720;
    private const float Height = 98;
    private const float ScoreHeight = 50;
    private const float TeamWidth = 268;
    private const float Radius = 10;
    private const float Margin = 18;
    private const float Stripe = 5;
    private const float ScoreMiddle = Top + ScoreHeight / 2;
    private const float FactsMiddle = Top + 65;
    private const float TrackTop = Top + 91;
    private const float TrackHeight = 5;
    private const float TrackMiddle = TrackTop + TrackHeight / 2;
    private const float PinRadius = 13;
    private const float FactSize = 18;
    private const float FactGap = 20;
    private const float WordGap = 4;
    private const float NextTankWidth = 170;
    private const float TankWidth = 290;
    private const float TankFace = 72;
    private const float TankGap = 8;
    private const float BrandMargin = 24;
    private const float BrandHeight = 46;

    private static readonly SKPoint Center = new(0.5f, 0.5f);
    private static readonly SKPoint TopOfTheImage = new(0.5f, 0);

    private readonly float left = (width - Width) / 2;

    public void Draw(HudState? state, string campaign, string brand)
    {
        if (brand.Length > 0)
            DrawBrand(brand);

        if (state is null)
            return;

        var match = state.Match;
        var tank = state.Tank;
        var area = SKRect.Create(left, Top, Width, Height);

        canvas.ClipTo(area, Radius);
        canvas.Rectangle(area, HudColors.Panel);

        DrawTeams(match);

        canvas.Restore();

        DrawMap(match, campaign);
        DrawFacts(state, tank);
        DrawTrack(match, tank);

        if (tank is not null)
            DrawTank(tank);
    }

    private void DrawBrand(string brand)
    {
        HudText[] texts =
        [
            new("L", HudTypeface.Condensed, 26, HudColors.Text),
            new("4", HudTypeface.Condensed, 26, HudColors.Highlight),
            new("D", HudTypeface.Condensed, 26, HudColors.Text),
            new("2", HudTypeface.Condensed, 26, HudColors.Highlight),
            new(brand, HudTypeface.SemiBold, 20, HudColors.SoftText)
            {
                Gap = 14
            }
        ];

        var textWidth = canvas.Width(texts);

        canvas.Panel(SKRect.Create(BrandMargin, BrandMargin, textWidth + 32, BrandHeight), 8, HudColors.Panel);
        canvas.Text(BrandMargin + 16, BrandMargin + BrandHeight / 2 + 1, texts);
    }

    private void DrawTeams(HudMatch match)
    {
        var right = left + Width;
        var survivors = SKRect.Create(left, Top, TeamWidth, ScoreHeight);
        var infected = SKRect.Create(right - TeamWidth, Top, TeamWidth, ScoreHeight);
        var fade = TeamWidth * 0.75f;

        canvas.Gradient(survivors, new SKPoint(left, 0), new SKPoint(left + fade, 0), HudColors.Survivors.WithAlpha(51), HudColors.Survivors.WithAlpha(0));
        canvas.Gradient(infected, new SKPoint(right, 0), new SKPoint(right - fade, 0), HudColors.Infected.WithAlpha(51), HudColors.Infected.WithAlpha(0));
        canvas.Rectangle(SKRect.Create(left, Top, Stripe, ScoreHeight), HudColors.Survivors);
        canvas.Rectangle(SKRect.Create(right - Stripe, Top, Stripe, ScoreHeight), HudColors.Infected);
        canvas.Rectangle(SKRect.Create(survivors.Right, Top, 1, ScoreHeight), HudColors.Line);
        canvas.Rectangle(SKRect.Create(infected.Left - 1, Top, 1, ScoreHeight), HudColors.Line);

        canvas.Text(left + Margin, ScoreMiddle, new HudText("Survivors", HudTypeface.SemiBold, 19, HudColors.Text));
        canvas.TextFromTheRight(survivors.Right - Margin, ScoreMiddle, new HudText(Number(match.SurvivorScore), HudTypeface.Condensed, 40, HudColors.Text));
        canvas.Text(infected.Left + Margin, ScoreMiddle, new HudText(Number(match.InfectedScore), HudTypeface.Condensed, 40, HudColors.Text));
        canvas.TextFromTheRight(right - Margin, ScoreMiddle, new HudText("Infected", HudTypeface.SemiBold, 19, HudColors.Text));
    }

    private void DrawMap(HudMatch match, string campaign)
    {
        var center = left + Width / 2;
        var half = match.Half == 1 ? "1st half" : "2nd half";
        var chapter = string.Create(CultureInfo.InvariantCulture, $"Map {match.Chapter} of {match.Chapters} · {half}");
        var hasCampaign = campaign.Length > 0;

        if (hasCampaign)
        {
            canvas.TextInTheMiddle(center, ScoreMiddle - 9, new HudText(campaign, HudTypeface.Bold, 18, HudColors.Text)
            {
                MaxWidth = Width - TeamWidth * 2 - 12
            });
        }

        canvas.TextInTheMiddle(center, ScoreMiddle + (hasCampaign ? 10 : 0), new HudText(chapter, HudTypeface.SemiBold, 16, HudColors.SoftText));
    }

    private void DrawFacts(HudState state, HudInfected? tank)
    {
        var match = state.Match;
        var facts = new List<HudText>();

        if (match.Phase == HudPhase.Ready)
            facts.Add(new HudText("Ready-up", HudTypeface.Bold, FactSize, HudColors.Warning));
        else if (match.FullBonus > 0)
            facts.AddRange(Bonus(match));

        if (match.Half == 2)
            facts.AddRange(Race(match));

        if (facts.Count > 0)
            canvas.Text(left + Margin, FactsMiddle, [.. facts]);

        HudText[] map =
        [
            Label("Map"),
            Value(Percent(match.Progress)),
            .. tank is null ? NextTank(state) : []
        ];

        canvas.TextFromTheRight(left + Width - Margin, FactsMiddle, map);
    }

    private static HudText[] Bonus(HudMatch match)
    {
        var share = (int)Math.Round(100.0 * match.Bonus / match.FullBonus);

        return
        [
            Label("Bonus"),
            new(Number(match.Bonus), HudTypeface.Condensed, 24, HudColors.Highlight)
            {
                Gap = WordGap
            },
            new(Percent(share), HudTypeface.Medium, FactSize, HudColors.SoftText)
            {
                Gap = WordGap
            }
        ];
    }

    private static HudText[] Race(HudMatch match)
    {
        var missing = match.InfectedScore - match.SurvivorScore;

        if (missing < 0)
            return [Label("Ahead by", FactGap), Value(Number(-missing))];

        return
        [
            Label("Needs", FactGap),
            Value(Number(missing + 1)),
            Label("to win", WordGap)
        ];
    }

    private static HudText[] NextTank(HudState state)
    {
        if (state.Match.Tank == TankPlan.Static)
            return [new("Static Tank", HudTypeface.SemiBold, FactSize, HudColors.Text) { Gap = FactGap }];

        if (state.Match.Tank == TankPlan.Event)
            return [new("Event Tank", HudTypeface.SemiBold, FactSize, HudColors.Text) { Gap = FactGap }];

        if (state.Match.Tank != TankPlan.Flow || state.Match.TankAt <= 0)
            return [];

        HudText[] position = [Label("Tank", FactGap), Value(Percent(state.Match.TankAt))];

        if (state.NextTank.Length == 0)
            return position;

        return
        [
            .. position,
            Label("·", WordGap),
            new(state.NextTank, HudTypeface.SemiBold, FactSize, HudColors.Text)
            {
                Gap = WordGap,
                MaxWidth = NextTankWidth
            }
        ];
    }

    private void DrawTrack(HudMatch match, HudInfected? tank)
    {
        var start = left + Margin;
        var length = Width - Margin * 2;
        var current = start + length * match.Progress / 100;
        var hasTankPin = match.Tank is TankPlan.Flow or TankPlan.Gone && match.TankAt > 0;

        canvas.Panel(SKRect.Create(start, TrackTop, length, TrackHeight), TrackHeight / 2, HudColors.Track);
        canvas.Panel(SKRect.Create(start, TrackTop, current - start, TrackHeight), TrackHeight / 2, HudColors.Survivors);

        if (match.WitchAt > 0)
            DrawPin(InfectedClass.Witch, start + length * match.WitchAt / 100, match.Progress > match.WitchAt);

        if (hasTankPin)
            DrawPin(InfectedClass.Tank, start + length * match.TankAt / 100, match.Progress > match.TankAt && tank is null);

        // The Tank that is being fought covers the place where it came from.
        if (tank is not null && hasTankPin && match.Progress == match.TankAt)
            return;

        canvas.Circle(new SKPoint(current, TrackMiddle), 7.5f, HudColors.Survivors);
        canvas.Circle(new SKPoint(current, TrackMiddle), 3.5f, SKColors.White);
    }

    private void DrawPin(InfectedClass kind, float position, bool isPast)
    {
        var center = new SKPoint(position, TrackMiddle);
        var picture = SKRect.Create(position - PinRadius + 2, TrackMiddle - PinRadius + 2, PinRadius * 2 - 4, PinRadius * 2 - 4);

        using var filter = isPast ? HudFilters.Gray(0.6f) : null;

        canvas.Circle(center, PinRadius, isPast ? HudColors.DeadStripe : HudColors.Infected);
        canvas.ClipTo(picture, picture.Width / 2);
        canvas.Face(AppConsts.HudInfectedAsset, HudCards.AssetOf(kind), picture, Center, 1, filter);
        canvas.Restore();
    }

    private void DrawTank(HudInfected tank)
    {
        var area = SKRect.Create(left + Width + TankGap, Top, TankWidth, Height);
        var start = area.Left + TankFace + 12;
        var end = area.Right - 14;
        var share = tank.FullHealth > 0 ? Math.Clamp((float)tank.Health / tank.FullHealth, 0, 1) : 0;
        var bar = SKRect.Create(start, Top + 39, end - start, 9);
        var health = new HudText(Number(tank.Health), HudTypeface.Condensed, 30, HudColors.Text);
        var nameWidth = end - start - canvas.Width(health) - 10;

        canvas.ClipTo(area, Radius);
        canvas.Rectangle(area, HudColors.Panel);
        canvas.Face(AppConsts.HudInfectedAsset, HudCards.AssetOf(InfectedClass.Tank), SKRect.Create(area.Left, Top, TankFace, Height), TopOfTheImage, 1, null);
        canvas.Rectangle(SKRect.Create(area.Left, area.Bottom - 4, TankWidth, 4), HudColors.Infected);
        canvas.Restore();

        canvas.Text(start, Top + 22, new HudText(tank.IsBot ? "Bot" : tank.Name, HudTypeface.Bold, 20, HudColors.Text)
        {
            MaxWidth = nameWidth
        });
        canvas.TextFromTheRight(end, Top + 22, health);
        canvas.Panel(bar, 3, HudColors.Track);
        canvas.Panel(SKRect.Create(bar.Left, bar.Top, bar.Width * share, bar.Height), 3, HudColors.Infected);

        if (!tank.IsBot && tank.Control >= 0)
        {
            canvas.Text(start, Top + 68, new HudText("Control", HudTypeface.Medium, 17, HudColors.SoftText), new HudText(Percent(tank.Control), HudTypeface.SemiBold, 17, HudColors.Text)
            {
                Gap = WordGap
            });
        }

        if (tank.Fire > 0)
            canvas.TextFromTheRight(end, Top + 68, new HudText(string.Create(CultureInfo.InvariantCulture, $"Fire {tank.Fire}s"), HudTypeface.SemiBold, 17, HudColors.Warning));
    }

    private static HudText Label(string text, float gap = 0)
    {
        return new HudText(text, HudTypeface.Medium, FactSize, HudColors.SoftText)
        {
            Gap = gap
        };
    }

    private static HudText Value(string text)
    {
        return new HudText(text, HudTypeface.SemiBold, FactSize, HudColors.Text)
        {
            Gap = WordGap
        };
    }

    private static string Number(int value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static string Percent(int value)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{value}%");
    }
}
