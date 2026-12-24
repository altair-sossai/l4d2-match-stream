using L4D2MatchStream.Publishing;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Publishing;

[TestClass]
public class SegmentQueueTests
{
    private const string First = "/buffer/0001-000000.ts";
    private const string Second = "/buffer/0001-000001.ts";
    private const string Third = "/buffer/0001-000002.ts";

    private static readonly DateTimeOffset Start = Clock.Start;
    private static readonly TimeSpan Delay = TimeSpan.FromMinutes(1);

    [TestMethod]
    public void TheNewestFileIsStillBeingWritten()
    {
        var queue = new SegmentQueue(Delay);

        queue.Accept([First], false, Start);

        Assert.IsTrue(queue.IsEmpty);
    }

    [TestMethod]
    public void ASegmentIsHeldForTheWholeDelay()
    {
        var queue = new SegmentQueue(Delay);

        queue.Accept([First, Second], false, Start);

        Assert.IsFalse(queue.TryTakeDue(Start.AddSeconds(59.9), out _));
        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(1), out var segment));
        Assert.AreEqual(First, segment.Path);
    }

    [TestMethod]
    public void TheDelayCountsFromTheMomentTheSegmentWasComplete()
    {
        var queue = new SegmentQueue(Delay);

        queue.Accept([First, Second], false, Start);
        queue.Accept([First, Second, Third], false, Start.AddSeconds(2));

        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(1), out _));
        Assert.IsFalse(queue.TryTakeDue(Start.AddMinutes(1), out _));
        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(1).AddSeconds(2), out var segment));
        Assert.AreEqual(Second, segment.Path);
    }

    [TestMethod]
    public void EveryFileIsCompleteWhenTheCaptureEnded()
    {
        var queue = new SegmentQueue(Delay);

        queue.Accept([First, Second], true, Start);

        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(1), out _));
        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(1), out var last));
        Assert.AreEqual(Second, last.Path);
        Assert.IsTrue(queue.IsEmpty);
    }

    [TestMethod]
    public void AFileIsAcceptedOnlyOnce()
    {
        var queue = new SegmentQueue(Delay);

        queue.Accept([First, Second], false, Start);
        queue.Accept([First, Second], false, Start.AddSeconds(1));
        queue.Accept([Second, Third], false, Start.AddSeconds(2));

        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(2), out _));
        Assert.IsTrue(queue.TryTakeDue(Start.AddMinutes(2), out var second));
        Assert.AreEqual(Second, second.Path);
        Assert.IsTrue(queue.IsEmpty);
    }

    [TestMethod]
    public void TheRunOfASegmentIsTheStartOfItsName()
    {
        var segment = new Segment
        {
            Path = Path.Combine("buffer", "0007-000012.ts"),
            CompletedAt = Start
        };

        Assert.AreEqual("0007", segment.Run());
    }
}
