namespace L4D2MatchStream.Publishing;

/// <summary>
/// A time the stream was opened: when its first image was captured and when it was sent. The distance between the two lasts until the stream is opened again.
/// </summary>
public class StreamOpening
{
    public required DateTimeOffset CapturedAt { get; init; }

    public required DateTimeOffset SentAt { get; init; }
}
