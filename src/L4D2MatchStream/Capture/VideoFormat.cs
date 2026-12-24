using System.Globalization;

namespace L4D2MatchStream.Capture;

public class VideoFormat
{
    public int Width { get; init; } = 1280;

    public int Height { get; init; } = 720;

    public int FramesPerSecond { get; init; } = 60;

    public int BitrateInKbps { get; init; } = 6000;

    public string Fill(string argument)
    {
        var width = Width.ToString(CultureInfo.InvariantCulture);
        var height = Height.ToString(CultureInfo.InvariantCulture);
        var framesPerSecond = FramesPerSecond.ToString(CultureInfo.InvariantCulture);
        var bitrate = BitrateInKbps.ToString(CultureInfo.InvariantCulture);
        var buffer = (BitrateInKbps * AppConsts.VideoBufferSeconds).ToString(CultureInfo.InvariantCulture);

        var withWidth = argument.Replace(AppConsts.WidthPlaceholder, width);
        var withHeight = withWidth.Replace(AppConsts.HeightPlaceholder, height);
        var withFramesPerSecond = withHeight.Replace(AppConsts.FramesPerSecondPlaceholder, framesPerSecond);
        var withBitrate = withFramesPerSecond.Replace(AppConsts.VideoBitratePlaceholder, bitrate);

        return withBitrate.Replace(AppConsts.VideoBufferPlaceholder, buffer);
    }
}
