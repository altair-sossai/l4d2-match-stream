using System.Globalization;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudCards(HudCanvas canvas, float width)
{
    private const float Top = 942;
    private const float CardWidth = 224;
    private const float CardHeight = 116;
    private const float FaceWidth = 66;
    private const float FaceHeight = 72;
    private const float Radius = 8;
    private const float Margin = 24;
    private const float Gap = 8;
    private const float GapBetweenTeams = 32;
    private const float Padding = 12;
    private const float NameMiddle = Top + 24;
    private const float HealthMiddle = Top + 50;
    private const float FootMiddle = Top + 94;
    private const float BarHeight = 8;
    private const float HeadZoom = 1.75f;
    private const float FullHealth = 100;
    private const float FullHealthDown = 300;

    private static readonly SKPoint Center = new(0.5f, 0.5f);
    private static readonly SKPoint Head = new(0.5f, 0.12f);

    public static string AssetOf(InfectedClass kind)
    {
        return kind.ToString().ToLowerInvariant();
    }

    public void Draw(HudState state)
    {
        // Nobody plays while the teams get ready or the match is paused.
        if (state.Match.Phase is HudPhase.Ready or HudPhase.Pause)
            return;

        var survivorsWidth = TeamWidth(state.Survivors.Count);
        var infectedWidth = TeamWidth(state.Infected.Count);
        var isFull = Math.Max(state.Survivors.Count, state.Infected.Count) >= AppConsts.HudTeamSize;

        var survivorsLeft = isFull ? Margin : (width - survivorsWidth - GapBetweenTeams - infectedWidth) / 2;
        var infectedLeft = isFull ? width - Margin - infectedWidth : survivorsLeft + survivorsWidth + GapBetweenTeams;

        for (var index = 0; index < state.Survivors.Count; index++)
        {
            var survivor = state.Survivors[index];

            DrawSurvivor(survivor, Area(survivorsLeft, index), survivor.Id == state.Match.WatchedPlayer);
        }

        for (var index = 0; index < state.Infected.Count; index++)
        {
            var infected = state.Infected[index];

            DrawInfected(infected, Area(infectedLeft, index), infected.Id == state.Match.WatchedPlayer);
        }
    }

    private static float TeamWidth(int players)
    {
        return Math.Max(players * (CardWidth + Gap) - Gap, 0);
    }

    private static SKRect Area(float left, int index)
    {
        return SKRect.Create(left + index * (CardWidth + Gap), Top, CardWidth, CardHeight);
    }

    private void DrawSurvivor(HudSurvivor survivor, SKRect area, bool isWatched)
    {
        var isDead = survivor.State == SurvivorState.Dead;
        var isDown = survivor.State is SurvivorState.Down or SurvivorState.Hanging;
        var isLastLife = survivor.IsOnLastLife && survivor.State == SurvivorState.Up;
        var text = isLastLife ? HudColors.LastLifeText : isDead ? HudColors.SoftText : HudColors.Text;

        using var filter = isDead ? HudFilters.Gray(0.4f) : isLastLife ? HudFilters.Gray(1.1f) : null;

        canvas.ClipTo(area, Radius);

        if (isLastLife)
            DrawGradient(area, HudColors.LastLifeTop, HudColors.LastLifeBottom);
        else if (isDown)
            DrawGradient(area, HudColors.DownTop, HudColors.DownBottom);
        else
            canvas.Rectangle(area, HudColors.Panel);

        DrawFrame(area, AppConsts.HudSurvivorAsset, survivor.Character, Head, HeadZoom, filter, isLastLife ? SKColors.White : isDead ? HudColors.DeadStripe : HudColors.Survivors, isLastLife ? HudColors.LastLifeLine : HudColors.Line);
        canvas.Restore();

        DrawName(area, survivor.Name, text);

        if (isDead)
        {
            DrawHealth(area, null, text, HudColors.Track, 0, 0, HudColors.Track);
            canvas.Text(area.Left + Padding, FootMiddle, new HudText("Dead", HudTypeface.SemiBold, 18, HudColors.SoftText));

            return;
        }

        var health = survivor.Health + survivor.HealthBuffer;
        var full = isDown ? FullHealthDown : FullHealth;
        var color = isLastLife ? HudColors.LastLifeText : isDown ? HudColors.Infected : HealthColor(health);

        DrawHealth(area, health, text, color, survivor.Health / full, survivor.HealthBuffer / full, isLastLife ? HudColors.LastLifeTrack : HudColors.Track);
        canvas.Icon(survivor.Primary, area.Left + Padding, FootMiddle, new SKSize(100, 25), text, false);

        if (isDown)
        {
            var state = survivor.State == SurvivorState.Hanging ? "Hanging" : survivor.Falls == 0 ? "1st down" : "2nd down";

            canvas.TextFromTheRight(area.Right - Padding, FootMiddle, new HudText(state, HudTypeface.SemiBold, 18, HudColors.DownText));
        }
        else
        {
            DrawKit(survivor.Kit, area.Right - Padding, text);
        }

        if (isWatched)
            DrawWatched(area);
    }

    private void DrawInfected(HudInfected infected, SKRect area, bool isWatched)
    {
        var isDead = infected.State == InfectedState.Dead;
        var isGhost = infected.State == InfectedState.Ghost;
        var text = isDead ? HudColors.SoftText : isGhost ? HudColors.GhostText : HudColors.Text;
        var face = isDead ? AppConsts.HudUnknownFace : AssetOf(infected.Class);

        using var filter = isDead ? HudFilters.Gray(0.6f) : isGhost ? HudFilters.Gray(0.75f) : null;

        canvas.ClipTo(area, Radius);
        canvas.Rectangle(area, HudColors.Panel);
        DrawFrame(area, AppConsts.HudInfectedAsset, face, Center, 1, filter, HudColors.Infected, HudColors.Line);
        canvas.Restore();

        DrawName(area, infected.IsBot ? "Bot" : infected.Name, text);

        if (isDead)
        {
            DrawHealth(area, null, text, HudColors.Track, 0, 0, HudColors.Track);
            canvas.Text(area.Left + Padding, FootMiddle, new HudText("Dead", HudTypeface.SemiBold, 18, HudColors.SoftText));

            if (infected.SpawnWait > 0)
                canvas.TextInTheMiddle(area.Left + FaceWidth / 2, Top + 38, new HudText(infected.SpawnWait.ToString(CultureInfo.InvariantCulture), HudTypeface.Condensed, 42, HudColors.Text));

            return;
        }

        var share = infected.FullHealth > 0 ? (float)infected.Health / infected.FullHealth : 0;

        DrawHealth(area, infected.Health, text, isGhost ? HudColors.GhostBar : HudColors.Infected, share, 0, HudColors.Track);
        canvas.Text(area.Left + Padding, FootMiddle, new HudText(infected.Class.ToString(), HudTypeface.SemiBold, 18, HudColors.Text));

        if (isGhost)
            canvas.TextFromTheRight(area.Right - Padding, FootMiddle, new HudText("Ghost", HudTypeface.SemiBold, 18, HudColors.SoftText));
        else if (infected.AbilityWait > 0)
            canvas.TextFromTheRight(area.Right - Padding, FootMiddle, new HudText(string.Create(CultureInfo.InvariantCulture, $"Ability {infected.AbilityWait}s"), HudTypeface.SemiBold, 18, HudColors.SoftText));

        if (isWatched)
            DrawWatched(area);
    }

    private void DrawGradient(SKRect area, SKColor top, SKColor bottom)
    {
        canvas.Gradient(area, new SKPoint(0, area.Top), new SKPoint(0, area.Bottom), top, bottom);
    }

    private void DrawFrame(SKRect area, string format, string name, SKPoint focus, float zoom, SKColorFilter? filter, SKColor stripe, SKColor line)
    {
        canvas.Face(format, name, SKRect.Create(area.Left, area.Top, FaceWidth, FaceHeight), focus, zoom, filter);
        canvas.Rectangle(SKRect.Create(area.Left, area.Top, area.Width, 4), stripe);
        canvas.Rectangle(SKRect.Create(area.Left, area.Top + FaceHeight, area.Width, 1), line);
    }

    private void DrawName(SKRect area, string name, SKColor color)
    {
        canvas.Text(area.Left + FaceWidth + Padding, NameMiddle, new HudText(name, HudTypeface.SemiBold, 20, color)
        {
            MaxWidth = area.Width - FaceWidth - Padding * 2
        });
    }

    private void DrawHealth(SKRect area, int? health, SKColor text, SKColor color, float share, float bufferShare, SKColor track)
    {
        var start = area.Left + FaceWidth + Padding;
        var end = area.Right - Padding;

        if (health is not null)
        {
            var number = new HudText(health.Value.ToString("N0", CultureInfo.InvariantCulture), HudTypeface.Condensed, 28, text);

            canvas.TextFromTheRight(end, HealthMiddle, number);

            end -= canvas.Width(number) + 10;
        }

        var bar = SKRect.Create(start, HealthMiddle - BarHeight / 2, end - start, BarHeight);
        var healthWidth = bar.Width * Math.Clamp(share, 0, 1);
        var bufferWidth = Math.Min(bar.Width * Math.Max(bufferShare, 0), bar.Width - healthWidth);

        canvas.ClipTo(bar, 3);
        canvas.Rectangle(bar, track);
        canvas.Rectangle(SKRect.Create(bar.Left, bar.Top, healthWidth, bar.Height), color);
        canvas.Rectangle(SKRect.Create(bar.Left + healthWidth, bar.Top, bufferWidth, bar.Height), color.WithAlpha(115));
        canvas.Restore();
    }

    private void DrawKit(IReadOnlyList<string> kit, float right, SKColor color)
    {
        var edge = right;

        foreach (var item in kit.Reverse())
        {
            var iconWidth = canvas.Icon(item, edge, FootMiddle, new SKSize(36, 23), color, true);

            if (iconWidth > 0)
                edge -= iconWidth + 9;
        }
    }

    private void DrawWatched(SKRect area)
    {
        var outline = SKRect.Inflate(area, 1.5f, 1.5f);

        canvas.Outline(outline, Radius + 1.5f, 3, HudColors.Highlight);
    }

    private static SKColor HealthColor(int health)
    {
        if (health >= 40)
            return HudColors.Healthy;

        return health >= 25 ? HudColors.Warning : HudColors.Infected;
    }
}
