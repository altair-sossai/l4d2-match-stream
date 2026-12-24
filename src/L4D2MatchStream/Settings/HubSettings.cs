namespace L4D2MatchStream.Settings;

public class HubSettings
{
    public string Url { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string Site => Url.TrimEnd(AppConsts.UrlSeparator);

    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan SettingsInterval { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan MatchesInterval { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
}
