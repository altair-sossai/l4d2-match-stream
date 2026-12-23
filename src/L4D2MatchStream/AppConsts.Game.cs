namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string AddressPlaceholder = "{address}";
    public const string ConsolePortPlaceholder = "{consolePort}";
    public const string StatusCommand = "status";
    public const string ConnectCommand = "connect ";
    public const string QuitCommand = "quit";
    public const string ConnectedMarker = "hostname:";
    public const char ConsoleLineBreak = '\n';
    public const int ConsoleBufferSize = 65536;

    public static readonly TimeSpan ConsoleStatusListen = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan ConsoleCommandListen = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan GameQuitTimeout = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan ProcessPollInterval = TimeSpan.FromMilliseconds(500);
}
