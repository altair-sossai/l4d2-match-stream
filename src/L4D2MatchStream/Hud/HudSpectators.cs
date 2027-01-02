using System.Globalization;
using L4D2MatchStream.Hud.Models;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

// Who watches the match, in the corner at the bottom right, in the order of the queue for the next game.
public class HudSpectators(HudCanvas canvas, float width)
{
    private const int Rows = 4;
    private const int Places = Rows * 2;
    private const float Margin = 16;
    private const float Padding = 14;
    private const float ColumnWidth = 254;
    private const float HeaderHeight = 42;
    private const float HeaderMiddle = 23;
    private const float LineTop = 41;
    private const float LineHeight = 1.5f;
    private const float FirstRowMiddle = 58;
    private const float RowHeight = 27;
    private const float BottomPadding = 8;
    private const float HeaderSize = 24;
    private const float PlaceSize = 21;
    private const float NameSize = 23;
    private const float PlaceRight = 18;
    private const float NameLeft = 28;
    private const float NameGap = 12;

    public void Draw(HudState state)
    {
        if (state.SpectatorCount == 0)
            return;

        var columns = state.SpectatorCount > Rows ? 2 : 1;
        var rows = Math.Min(state.SpectatorCount, Rows);
        var size = new SKSize(columns * ColumnWidth + Padding * 2, HeaderHeight + rows * RowHeight + BottomPadding);
        var panel = SKRect.Create(width - Margin - size.Width, AppConsts.HudDesignHeight - Margin - size.Height, size.Width, size.Height);

        // The last place tells how many did not fit.
        var shown = state.SpectatorCount > Places ? Places - 1 : Places;
        var count = state.SpectatorCount.ToString(CultureInfo.InvariantCulture);

        canvas.Rectangle(panel, HudColors.Panel);
        canvas.Text(panel.Left + Padding, panel.Top + HeaderMiddle, new HudText("SPECS ", HeaderSize, HudColors.Text), new HudText($"({count})", HeaderSize, HudColors.Label));
        canvas.Rectangle(SKRect.Create(panel.Left + Padding, panel.Top + LineTop, panel.Width - Padding * 2, LineHeight), HudColors.Line);

        foreach (var (index, spectator) in state.Spectators.Take(shown).Index())
            DrawSpectator(spectator, Position(panel, index));

        if (state.SpectatorCount > Places)
        {
            var more = (state.SpectatorCount - shown).ToString(CultureInfo.InvariantCulture);
            var last = Position(panel, shown);

            canvas.Text(last.X + NameLeft, last.Y, new HudText($"+{more} MORE", PlaceSize, HudColors.Label));
        }
    }

    private void DrawSpectator(HudSpectator spectator, SKPoint position)
    {
        var name = new HudText(spectator.Name, NameSize, HudColors.Text)
        {
            MaxWidth = ColumnWidth - NameLeft - NameGap
        };

        if (spectator.Place > 0)
            canvas.TextFromTheRight(position.X + PlaceRight, position.Y, new HudText(spectator.Place.ToString(CultureInfo.InvariantCulture), PlaceSize, HudColors.Highlight));

        canvas.Text(position.X + NameLeft, position.Y, name);
    }

    private static SKPoint Position(SKRect panel, int index)
    {
        return new SKPoint(panel.Left + Padding + index / Rows * ColumnWidth, panel.Top + FirstRowMiddle + index % Rows * RowHeight);
    }
}
