using System.Globalization;
using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Hud;

// The HUD only covers a band at the top and another at the bottom of the video: the image has the two, one below the other, and the capture puts each one in its place.
public class HudFrame(VideoFormat video)
{
    public int Width { get; } = video.Width;

    public float Scale { get; } = Math.Min(video.Width / AppConsts.HudDesignWidth, video.Height / AppConsts.HudDesignHeight);

    public int TopHeight => EvenHeight(AppConsts.HudDesignTop);

    public int BottomHeight => EvenHeight(AppConsts.HudDesignBottom);

    public int Height => TopHeight + BottomHeight;

    public string Fill(string argument, string image)
    {
        var height = Height.ToString(CultureInfo.InvariantCulture);
        var topHeight = TopHeight.ToString(CultureInfo.InvariantCulture);
        var withHeight = argument.Replace(AppConsts.HudHeightPlaceholder, height);
        var withTopHeight = withHeight.Replace(AppConsts.HudTopHeightPlaceholder, topHeight);

        return withTopHeight.Replace(AppConsts.HudImagePlaceholder, image);
    }

    // The colours of the video are kept for each two lines, so both bands start at an even one.
    private int EvenHeight(float designHeight)
    {
        return (int)Math.Ceiling(designHeight * Scale / 2) * 2;
    }
}
