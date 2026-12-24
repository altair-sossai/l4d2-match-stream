using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Tests.Capture;

[TestClass]
public class VideoFormatTests
{
    [TestMethod]
    public void TheSizeTheFramesAndTheBitrateFillTheirPlaces()
    {
        var video = new VideoFormat
        {
            Width = 1920,
            Height = 1080,
            FramesPerSecond = 30,
            BitrateInKbps = 9000
        };

        Assert.AreEqual("1920x1080", video.Fill("{width}x{height}"));
        Assert.AreEqual("30", video.Fill("{framesPerSecond}"));
        Assert.AreEqual("9000k", video.Fill("{videoBitrate}k"));
    }

    [TestMethod]
    public void TheBufferIsTwoSecondsOfTheBitrate()
    {
        var video = new VideoFormat
        {
            BitrateInKbps = 9000
        };

        Assert.AreEqual("18000k", video.Fill("{videoBuffer}k"));
    }

    [TestMethod]
    public void AnArgumentWithNoPlaceStaysAsItIs()
    {
        var video = new VideoFormat();

        Assert.AreEqual("-draw_mouse", video.Fill("-draw_mouse"));
    }
}
