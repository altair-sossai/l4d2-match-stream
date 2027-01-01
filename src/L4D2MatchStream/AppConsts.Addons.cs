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
    public const long FontArchiveMaxBytes = 4 * FontResponseMaxBytes;
    public const long WorkshopResponseMaxBytes = 8 * 1024 * 1024;
    public const int AddonCopyBufferSize = 81920;
    public const int ChatSchemeMaxBytes = 1024 * 1024;
    public const string ChatFontAddon = "stream_chat_font.vpk";
    public const string ChatFontAddonInformation = "\"AddonInfo\"\r\n{\r\n\taddontitle \"Chat font of the broadcast\"\r\n\taddonauthor \"l4d2-match-stream\"\r\n}\r\n";
    public const string ChatFontKey = "\"ChatFont\"";
    public const string FontTallPattern = "\"tall\"\\s+\"(?<tall>[0-9]+)\"";
    public const string FontTallGroup = "tall";
    public const char BlockStart = '{';
    public const char BlockEnd = '}';
    public const int ChatFontGamePercent = 100;
    public const int ChatFontMinPercent = 50;
    public const int ChatFontMaxPercent = 300;
    public const string GamePackage = "../pak01_dir.vpk";
    public const string PackageDirectorySuffix = "_dir.vpk";
    public const string PackageArchiveSuffix = "_{0:000}.vpk";
    public const string PackageEntryNames = "{0}\0{1}\0{2}\0";
    public const string PackageRootFolder = " ";
    public const string AddonInformationExtension = "txt";
    public const string AddonInformationName = "addoninfo";
    public const string ChatSchemeExtension = "res";
    public const string ChatSchemeFolder = "resource";
    public const string ChatSchemeName = "chatscheme";
    public const uint PackageSignature = 0x55AA1234;
    public const uint PackageFirstVersion = 1;
    public const uint PackageHeaderLength = 12;
    public const uint ChecksumPolynomial = 0xEDB88320;
    public const ushort PackageOwnArchive = 0x7FFF;
    public const ushort PackageEntryEnd = 0xFFFF;
    public const int BitsOfAByte = 8;

    public static readonly string[] FontExtensions = [".ttf", ".otf"];
    public static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];
    public static readonly TimeSpan AddonRequestTimeout = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan AddonDownloadTimeout = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan AddonsInterval = TimeSpan.FromHours(6);
    public static readonly TimeSpan AddonsRetryInterval = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan AddonsBusyInterval = TimeSpan.FromMinutes(1);
}
