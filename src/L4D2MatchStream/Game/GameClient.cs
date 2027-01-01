using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Game.Enums;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Game;

public class GameClient(GameSettings settings, TimeProvider time, ILogger<GameClient> logger) : IGameClient
{
    private string positionOnEntry = string.Empty;
    private string playerOnEntry = string.Empty;
    private DateTimeOffset drawDeadline;
    private bool isDrawing;

    public bool IsRunning
    {
        get
        {
            var processes = Process.GetProcessesByName(settings.ProcessName);

            foreach (var process in processes)
                process.Dispose();

            return processes.Length > 0;
        }
    }

    public void Start(string address, VideoFormat video)
    {
        var start = new ProcessStartInfo
        {
            FileName = settings.Executable,
            WorkingDirectory = settings.WorkingDirectory,
            UseShellExecute = false
        };

        var settingsVariables = start.Environment.Keys
            .Where(name => name.StartsWith(AppConsts.SettingsVariablePrefix, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var name in settingsVariables)
            start.Environment.Remove(name);

        var consolePort = settings.ConsolePort.ToString(CultureInfo.InvariantCulture);
        var clientPort = settings.ClientPort.ToString(CultureInfo.InvariantCulture);

        foreach (var argument in settings.Arguments)
        {
            var withAddress = argument.Replace(AppConsts.AddressPlaceholder, address);
            var withConsolePort = withAddress.Replace(AppConsts.ConsolePortPlaceholder, consolePort);
            var withClientPort = withConsolePort.Replace(AppConsts.ClientPortPlaceholder, clientPort);
            var withVideo = video.Fill(withClientPort);

            start.ArgumentList.Add(withVideo);
        }

        using var process = Process.Start(start);

        logger.LogInformation("The game was started at {Width}x{Height} to join {Address}.", video.Width, video.Height, address);
    }

    public async Task<GameState> StateAsync(CancellationToken cancellationToken)
    {
        string output;

        try
        {
            output = await ConsoleAsync([AppConsts.StatusCommand, AppConsts.PositionCommand, AppConsts.NameCommand], AppConsts.ConsoleStatusListen, cancellationToken);
        }
        catch (SocketException)
        {
            output = string.Empty;
        }

        // The console also carries what the players write, so an answer only counts at the start of a line.
        var connected = Regex.IsMatch(output, AppConsts.ConnectedPattern, RegexOptions.Multiline);
        var answer = Regex.Match(output, AppConsts.PositionPattern, RegexOptions.Multiline);
        var position = answer.Value;
        var spawned = answer.Success && position != AppConsts.LoadingPosition;
        var name = Regex.Match(output, AppConsts.NamePattern, RegexOptions.Multiline);
        var player = $"\"{name.Groups["name"].Value}\"";
        var lines = output.Split(AppConsts.ConsoleLineBreak);
        var own = lines.LastOrDefault(line => name.Success && line.StartsWith(AppConsts.PlayerLineStart) && line.Contains(player));

        // A game sent back into the server, as a new match does with the account, or one changing map keeps answering its last position while it loads, so its own line of the status has the last word.
        var loading = own is not null && !own.Contains(AppConsts.ActivePlayerMarker);

        if (!connected || !spawned || loading)
        {
            positionOnEntry = string.Empty;
            isDrawing = false;

            return connected ? GameState.Loading : GameState.Offline;
        }

        // The server gives a player a new number each time it comes in: a game that left and came back between two checks is told by it.
        var number = Regex.Match(own ?? string.Empty, AppConsts.PlayerIdPattern);
        var playerId = number.Groups["id"].Value;

        if (isDrawing && playerId == playerOnEntry)
            return GameState.Playing;

        var now = time.GetUtcNow();

        // A game that has just come in can be on the list of players some seconds before it draws the match, and a video mode set in those seconds left the picture black for the whole broadcast. Until it draws, it keeps answering the position it came in with. The first check only keeps that position, whatever the checks before it saw, and the game is taken for playing when the position changes, or after a while when there is nobody to watch.
        if (positionOnEntry.Length == 0 || playerId != playerOnEntry)
        {
            positionOnEntry = position;
            playerOnEntry = playerId;
            drawDeadline = now + AppConsts.GameDrawTimeout;
            isDrawing = false;

            return GameState.Loading;
        }

        if (position == positionOnEntry && now < drawDeadline)
            return GameState.Loading;

        isDrawing = true;

        return GameState.Playing;
    }

    public async Task SendAsync(IReadOnlyList<string> commands, CancellationToken cancellationToken)
    {
        try
        {
            await ConsoleAsync(commands, AppConsts.ConsoleCommandListen, cancellationToken);
        }
        catch (SocketException exception)
        {
            logger.LogWarning("The console of the game did not take the commands: {Message}", exception.Message);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (!IsRunning)
            return;

        await SendAsync([AppConsts.QuitCommand], cancellationToken);

        var deadline = time.GetUtcNow() + AppConsts.GameQuitTimeout;

        while (IsRunning && time.GetUtcNow() < deadline)
            await Task.Delay(AppConsts.ProcessPollInterval, time, cancellationToken);

        foreach (var process in Process.GetProcessesByName(settings.ProcessName))
        {
            process.Kill(true);
            process.Dispose();
        }

        logger.LogInformation("The game was closed.");
    }

    private async Task<string> ConsoleAsync(IReadOnlyList<string> commands, TimeSpan listen, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();

        await client.ConnectAsync(IPAddress.Loopback, settings.ConsolePort, cancellationToken);

        var stream = client.GetStream();
        var text = string.Join(AppConsts.ConsoleLineBreak, commands) + AppConsts.ConsoleLineBreak;
        var bytes = Encoding.UTF8.GetBytes(text);

        await stream.WriteAsync(bytes, cancellationToken);

        using var listening = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        listening.CancelAfter(listen);

        var output = new StringBuilder();
        var buffer = new byte[AppConsts.ConsoleBufferSize];

        try
        {
            while (true)
            {
                var read = await stream.ReadAsync(buffer, listening.Token);

                if (read == 0)
                    break;

                var received = Encoding.UTF8.GetString(buffer, 0, read);

                output.Append(received);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
        catch (IOException)
        {
        }

        return output.ToString();
    }
}
