namespace L4D2MatchStream.Publishing;

/// <summary>
/// A time the stream was opened: when its first image was captured, when the stream was opened for the first time and how much video had been sent until then. YouTube joins what comes after a stop to what came before it, so the place of an image in the video is counted by what was sent, not by the clock.
/// </summary>
public class StreamOpening
{
    public required DateTimeOffset CapturedAt { get; init; }

    public required DateTimeOffset StreamStartedAt { get; init; }

    public required TimeSpan SentBefore { get; init; }
}
