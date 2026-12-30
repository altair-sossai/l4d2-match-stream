using System.Globalization;
using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Hud;

// The HUD only covers a band at the top and another at the bottom of the video: the image has the two, one below the other, and the capture puts each one in its place.
public class HudFrame(VideoFormat video)
{
    public int Width { get; } = video.Width;

    public float Scale { get; } = Math.Min(video.Width / AppConsts.HudDesignWidth, video.Height / AppConsts.HudDesignHeight);

    // The colours of the video are kept for each two lines, so both bands start at an even one.
    public int BandHeight => (int)Math.Ceiling(AppConsts.HudDesignBand * Scale / AppConsts.HudBands) * AppConsts.HudBands;

    public int Height => BandHeight * AppConsts.HudBands;

    public string Fill(string argument, string image)
    {
        var height = Height.ToString(CultureInfo.InvariantCulture);
        var withHeight = argument.Replace(AppConsts.HudHeightPlaceholder, height);

        return withHeight.Replace(AppConsts.HudImagePlaceholder, image);
    }
}
