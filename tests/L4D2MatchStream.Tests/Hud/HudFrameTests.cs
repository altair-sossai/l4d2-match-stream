using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;

namespace L4D2MatchStream.Tests.Hud;

[TestClass]
public class HudFrameTests
{
    [TestMethod]
    [DataRow(1920, 1080, 272, 174)]
    [DataRow(1280, 720, 182, 116)]
    public void Has_a_band_at_the_top_and_a_smaller_one_at_the_bottom(int width, int height, int topHeight, int bottomHeight)
    {
        var frame = Create(width, height);

        Assert.AreEqual(topHeight, frame.TopHeight);
        Assert.AreEqual(bottomHeight, frame.BottomHeight);
        Assert.AreEqual(topHeight + bottomHeight, frame.Height);
    }

    [TestMethod]
    public void Tells_the_capture_where_each_band_is()
    {
        var frame = Create(1920, 1080);

        Assert.AreEqual("crop=iw:272:0:0 446 hud.raw", frame.Fill("crop=iw:{hudTopHeight}:0:0 {hudHeight} {hudImage}", "hud.raw"));
    }

    private static HudFrame Create(int width, int height)
    {
        var video = new VideoFormat
        {
            Width = width,
            Height = height
        };

        return new HudFrame(video);
    }
}
