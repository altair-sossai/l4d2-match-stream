using System.Diagnostics.CodeAnalysis;

namespace L4D2MatchStream.Publishing;

public class SegmentQueue(TimeSpan delay)
{
    private readonly Queue<Segment> segments = new();

    private string lastPath = string.Empty;

    public bool IsEmpty => segments.Count == 0;

    public void Accept(IReadOnlyList<string> files, bool finished, DateTimeOffset now)
    {
        var completed = finished ? files.Count : files.Count - 1;

        for (var index = 0; index < completed; index++)
        {
            var path = files[index];

            if (string.CompareOrdinal(path, lastPath) <= 0)
                continue;

            var segment = new Segment
            {
                Path = path,
                CompletedAt = now
            };

            segments.Enqueue(segment);
            lastPath = path;
        }
    }

    public bool HasDue(DateTimeOffset now)
    {
        return segments.TryPeek(out var segment) && segment.CompletedAt + delay <= now;
    }

    public bool TryTakeDue(DateTimeOffset now, [NotNullWhen(true)] out Segment? segment)
    {
        segment = null;

        return HasDue(now) && segments.TryDequeue(out segment);
    }
}
