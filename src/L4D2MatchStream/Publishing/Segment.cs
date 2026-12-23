namespace L4D2MatchStream.Publishing;

public class Segment
{
    public required string Path { get; init; }

    public required DateTimeOffset CompletedAt { get; init; }

    public string Run()
    {
        var name = System.IO.Path.GetFileName(Path);

        return name[..AppConsts.RunDigits];
    }
}
