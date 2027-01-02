using System.Runtime.InteropServices;
using L4D2MatchStream.Hud.Models;
using L4D2MatchStream.Settings;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudPainter(HudSettings settings)
{
    private HudAssets? assets;

    public byte[] Paint(HudState? state, HudFrame frame)
    {
        // The program builds the painter when it starts, also with the HUD off: a machine that cannot load the fonts fails here, where the broadcast goes on without the HUD.
        assets ??= new HudAssets();

        var drawing = new SKImageInfo(frame.Width, frame.Height, SKColorType.Bgra8888, SKAlphaType.Premul);

        using var surface = SKSurface.Create(drawing);

        var canvas = surface.Canvas;
        var hud = new HudCanvas(canvas, assets);
        var topScale = frame.Scale * AppConsts.HudTopZoom;
        var width = frame.Width / topScale;

        canvas.Clear(SKColors.Transparent);
        canvas.Save();
        canvas.ClipRect(SKRect.Create(frame.Width, frame.TopHeight));
        canvas.Scale(topScale);

        if (state is not null)
        {
            new HudStrip(hud, width).Draw(state);
            new HudScoreboard(hud, width).Draw(state);
            new HudSurvivorTeam(hud).Draw(state);
            new HudInfectedTeam(hud, width).Draw(state);
        }

        canvas.Restore();
        canvas.ClipRect(SKRect.Create(0, frame.TopHeight, frame.Width, frame.BottomHeight));
        canvas.Translate(0, frame.Height - AppConsts.HudDesignHeight * frame.Scale);
        canvas.Scale(frame.Scale);

        new HudBrand(hud).Draw(settings.Brand);

        if (state is not null)
        {
            new HudWatchedPlayer(hud, frame.Width / frame.Scale).Draw(state);
            new HudSpectators(hud, frame.Width / frame.Scale).Draw(state);
        }

        // The capture mixes the image with the video itself and expects colours that were not multiplied by the transparency.
        var output = new SKImageInfo(frame.Width, frame.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var image = new byte[output.BytesSize];
        var pinned = GCHandle.Alloc(image, GCHandleType.Pinned);

        try
        {
            if (!surface.ReadPixels(output, pinned.AddrOfPinnedObject(), output.RowBytes, 0, 0))
                throw new InvalidOperationException("The image of the HUD could not be read.");
        }
        finally
        {
            pinned.Free();
        }

        return image;
    }
}
