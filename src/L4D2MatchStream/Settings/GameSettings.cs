namespace L4D2MatchStream.Settings;

public class GameSettings
{
    public string Executable { get; init; } = string.Empty;

    public string[] Arguments { get; init; } = [];

    public string WorkingDirectory { get; init; } = string.Empty;

    public string ProcessName { get; init; } = string.Empty;

    public int ConsolePort { get; init; } = 27999;

    public int ClientPort { get; init; } = 27005;

    public string[] StartCommands { get; init; } = [];

    public string[] ConnectedCommands { get; init; } = [];

    public TimeSpan StartTimeout { get; init; } = TimeSpan.FromMinutes(3);

    public TimeSpan CheckInterval { get; init; } = TimeSpan.FromSeconds(15);

    public TimeSpan JoinTimeout { get; init; } = TimeSpan.FromSeconds(90);
}
