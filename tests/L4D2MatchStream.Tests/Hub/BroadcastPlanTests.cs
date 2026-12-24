using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Hub;

[TestClass]
public class BroadcastPlanTests
{
    private static readonly VideoFormat Fallback = new()
    {
        Width = 1280,
        Height = 720,
        FramesPerSecond = 60,
        BitrateInKbps = 6000
    };

    [TestMethod]
    public void ThePictureOfThePlanComesBeforeTheOneOfTheSettings()
    {
        var plan = Plans.Filming(1920, 1080, 30, 9000);

        var video = plan.VideoOr(Fallback);

        Assert.AreEqual(1920, video.Width);
        Assert.AreEqual(1080, video.Height);
        Assert.AreEqual(30, video.FramesPerSecond);
        Assert.AreEqual(9000, video.BitrateInKbps);
    }

    [TestMethod]
    public void APlanWithNoPictureUsesTheOneOfTheSettings()
    {
        var plan = Plans.Of(Plans.Title, BroadcastPrivacy.Public, 60);

        var video = plan.VideoOr(Fallback);

        Assert.AreEqual(1280, video.Width);
        Assert.AreEqual(720, video.Height);
        Assert.AreEqual(60, video.FramesPerSecond);
        Assert.AreEqual(6000, video.BitrateInKbps);
    }
}
