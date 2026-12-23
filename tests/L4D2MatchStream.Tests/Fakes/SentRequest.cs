namespace L4D2MatchStream.Tests.Fakes;

public class SentRequest
{
    public required HttpMethod Method { get; init; }

    public required string Url { get; init; }

    public string? Authorization { get; init; }

    public required string Body { get; init; }
}
