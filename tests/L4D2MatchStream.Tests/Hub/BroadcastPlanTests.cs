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

    [TestMethod]
    public void APictureOutsideTheLimitsIsBroughtBackToThem()
    {
        var tooSmall = Plans.Filming(-1, 0, 1, -9000);
        var tooLarge = Plans.Filming(100000, 100000, 1000, int.MaxValue);

        var smallest = tooSmall.VideoOr(Fallback);
        var largest = tooLarge.VideoOr(Fallback);

        Assert.AreEqual(640, smallest.Width);
        Assert.AreEqual(360, smallest.Height);
        Assert.AreEqual(15, smallest.FramesPerSecond);
        Assert.AreEqual(500, smallest.BitrateInKbps);
        Assert.AreEqual(3840, largest.Width);
        Assert.AreEqual(2160, largest.Height);
        Assert.AreEqual(60, largest.FramesPerSecond);
        Assert.AreEqual(51000, largest.BitrateInKbps);
    }

    [TestMethod]
    [DataRow(null, 3)]
    [DataRow(1, 1)]
    [DataRow(5, 5)]
    [DataRow(10, 10)]
    [DataRow(0, 1)]
    [DataRow(11, 10)]
    public void TheBroadcastsPerMatchOfThePlanStayWithinTheLimitsAndAreThreeWhenTheSiteSendsNone(int? maximumPerMatch, int expected)
    {
        var plan = Plans.Limited(maximumPerMatch);

        Assert.AreEqual(expected, plan.BroadcastsPerMatch());
    }
}
