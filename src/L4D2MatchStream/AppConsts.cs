namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string SettingsSection = "Stream";
    public const string SettingsVariablePrefix = SettingsSection + "__";
    public const string SettingsFileKey = "SettingsFile";
    public const string BroadcastPlanPath = "api/broadcast/settings";
    public const string YouTubeTokenPath = "api/broadcast/youtube-token";
    public const string OnAirPath = "api/broadcast/on-air";
    public const string KeyHeader = "Authorization";
    public const string ServerLivePath = "api/v1/servers/";
    public const string MatchesPath = "api/v1/matches";
    public const string MatchesOfServerQuery = "?server=";
    public const string ServerPagePath = "/servers/";
    public const char UrlSeparator = '/';
    public const long HubResponseMaxBytes = 1024 * 1024;

    public const string ServerPlaceholder = "{server}";
    public const string CampaignPlaceholder = "{campaign}";
    public const string ScorePlaceholder = "{score}";
    public const string DatePlaceholder = "{date}";
    public const string TitleDateFormat = "yyyy-MM-dd HH:mm";
    public const string OpeningBracket = "<";
    public const string ClosingBracket = ">";
    public const char WordSeparator = ' ';
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 5000;
    public const string ScoreSeparator = " x ";
    public const string PartSeparator = " | ";
    public const string NameSeparator = ", ";
    public const string LabelSeparator = ": ";
    public const string TeamLabel = "Team ";
    public const string MvpLabel = "MVP";
    public const string LineBreak = "\n";
    public const string BlockBreak = "\n\n";
    public const double MinimumDelaySeconds = 60;
    public const double MaximumDelaySeconds = 900;
    public const int MinimumVideoWidth = 640;
    public const int MaximumVideoWidth = 3840;
    public const int MinimumVideoHeight = 360;
    public const int MaximumVideoHeight = 2160;
    public const int MinimumFramesPerSecond = 15;
    public const int MaximumFramesPerSecond = 60;
    public const int MinimumVideoBitrateInKbps = 500;
    public const int MaximumVideoBitrateInKbps = 51000;
    public const int MinimumBroadcastsPerMatch = 1;
    public const int MaximumBroadcastsPerMatch = 10;
    public const int DefaultBroadcastsPerMatch = 3;

    public static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan DrainGrace = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan BroadcastRetryInterval = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan DescriptionSendInterval = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan OnAirReportInterval = TimeSpan.FromSeconds(20);
    public static readonly TimeSpan OnAirStatusInterval = TimeSpan.FromMinutes(1);
    public const int EmbedTries = 5;
    public static readonly char[] TitleEdges = [' ', '|', '-'];
}
