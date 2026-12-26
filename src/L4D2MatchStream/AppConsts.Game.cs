namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string AddressPlaceholder = "{address}";
    public const string ConsolePortPlaceholder = "{consolePort}";
    public const string ClientPortPlaceholder = "{clientPort}";
    public const string AddressPattern = @"\A[A-Za-z0-9][A-Za-z0-9.-]*:[0-9]{1,5}\z";
    public const string StatusCommand = "status";
    public const string PositionCommand = "getpos";
    public const string NameCommand = "name";
    public const string ConnectCommand = "connect ";
    public const string QuitCommand = "quit";
    public const string ConnectedMarker = "hostname:";
    public const string PositionMarker = "setpos ";
    public const string LoadingPosition = "setpos 0.000000 0.000000 0.000000";
    public const string NamePattern = "^\"name\" = \"(?<name>.*)\" \\( def\\.";
    public const string PlayerLineStart = "#";
    public const string ActivePlayerMarker = " active ";
    public const string PlayerIdPattern = "^#\\s*(?<id>[0-9]+)";
    public const string PositionPattern = "setpos [^;\\r\\n]*";
    public const char ConsoleLineBreak = '\n';
    public const int ConsoleBufferSize = 65536;

    public static readonly TimeSpan ConsoleStatusListen = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan ConsoleCommandListen = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan GameQuitTimeout = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan GameDrawTimeout = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan ProcessPollInterval = TimeSpan.FromMilliseconds(500);
}
