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
    private string positionWhileLoading = string.Empty;
    private DateTimeOffset? showDeadline;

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

        foreach (var argument in settings.Arguments)
        {
            var withAddress = argument.Replace(AppConsts.AddressPlaceholder, address);
            var withPort = withAddress.Replace(AppConsts.ConsolePortPlaceholder, consolePort);
            var withVideo = video.Fill(withPort);

            start.ArgumentList.Add(withVideo);
        }

        using var process = Process.Start(start);

        logger.LogInformation("The game was started at {Width}x{Height} to join {Address}.", video.Width, video.Height, address);
    }

    public async Task<GameState> StateAsync(CancellationToken cancellationToken)
    {
        try
        {
            var output = await ConsoleAsync([AppConsts.StatusCommand, AppConsts.PositionCommand, AppConsts.NameCommand], AppConsts.ConsoleStatusListen, cancellationToken);

            if (!output.Contains(AppConsts.ConnectedMarker))
                return GameState.Offline;

            var spawned = output.Contains(AppConsts.PositionMarker) && !output.Contains(AppConsts.LoadingPosition);
            var name = Regex.Match(output, AppConsts.NamePattern, RegexOptions.Multiline);
            var player = $"\"{name.Groups["name"].Value}\"";
            var lines = output.Split(AppConsts.ConsoleLineBreak);
            var own = lines.LastOrDefault(line => name.Success && line.StartsWith(AppConsts.PlayerLineStart) && line.Contains(player));

            // A game sent back into the server, as a new match does with the account, or one changing map keeps answering its last position while it loads. Commands sent then can leave the picture black, so its own line of the status has the last word.
            var loading = own is not null && !own.Contains(AppConsts.ActivePlayerMarker);
            var answer = Regex.Match(output, AppConsts.PositionPattern);
            var position = answer.Value;

            if (!spawned || loading)
            {
                positionWhileLoading = position;
                showDeadline = null;

                return GameState.Loading;
            }

            if (position != positionWhileLoading)
            {
                positionWhileLoading = string.Empty;

                return GameState.Playing;
            }

            // A game sent back into the server is active on its list some seconds before it draws the match, and until then it answers the position it had while it loaded. A video mode set in those seconds left the picture black for the whole broadcast. A game that never moves, with nobody to watch, is taken for playing after a while.
            var now = time.GetUtcNow();

            showDeadline ??= now + AppConsts.GameShowTimeout;

            if (now < showDeadline)
                return GameState.Loading;

            positionWhileLoading = string.Empty;

            return GameState.Playing;
        }
        catch (SocketException)
        {
            return GameState.Offline;
        }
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
