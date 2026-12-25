namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string WorkshopDetailsUrl = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
    public const string WorkshopCountField = "itemcount";
    public const string WorkshopItemField = "publishedfileids[{0}]";
    public const string WorkshopIdPattern = @"\A[0-9]{1,20}\z";
    public const string WorkshopFilePrefix = "workshop_";
    public const string AddonExtension = ".vpk";
    public const string PartialExtension = ".part";
    public const string FontMarkerPrefix = ".";
    public const string FontMarkerExtension = ".installed";
    public const int FontMarkerLength = 16;
    public const int WorkshopFound = 1;
    public const int GameAppId = 550;
    public const long FontResponseMaxBytes = 64 * 1024 * 1024;

    public static readonly string[] FontExtensions = [".ttf", ".otf"];
    public static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];
    public static readonly TimeSpan AddonRequestTimeout = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan AddonDownloadTimeout = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan AddonsInterval = TimeSpan.FromHours(6);
    public static readonly TimeSpan AddonsRetryInterval = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan AddonsBusyInterval = TimeSpan.FromMinutes(1);
}
