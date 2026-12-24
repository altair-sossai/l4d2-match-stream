namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string SettingsSection = "Stream";
    public const string SettingsVariablePrefix = SettingsSection + "__";
    public const string SettingsFileKey = "SettingsFile";
    public const string ServerLivePath = "api/v1/servers/";
    public const long HubResponseMaxBytes = 1024 * 1024;

    public const string ServerPlaceholder = "{server}";
    public const string CampaignPlaceholder = "{campaign}";
    public const string DatePlaceholder = "{date}";
    public const string TitleDateFormat = "yyyy-MM-dd HH:mm";
    public const string TitleOpeningBracket = "<";
    public const string TitleClosingBracket = ">";
    public const int TitleMaxLength = 100;
    public const double MinimumDelaySeconds = 60;
    public const double MaximumDelaySeconds = 900;

    public static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan DrainGrace = TimeSpan.FromMinutes(2);
}
