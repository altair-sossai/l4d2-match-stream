namespace L4D2MatchStream.Settings;

public class HubSettings
{
    public string Url { get; init; } = string.Empty;

    public string ServerPublicId { get; init; } = string.Empty;

    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
}
