using L4D2MatchStream.Capture;
using L4D2MatchStream.Game;
using L4D2MatchStream.Game.Enums;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeGameClient : IGameClient
{
    public bool IsRunning { get; set; }

    public bool IsConnected { get; set; }

    public bool IsLoading { get; set; }

    public List<string> Starts { get; } = [];

    public List<VideoFormat> Videos { get; } = [];

    public List<string> Commands { get; } = [];

    public int Stops { get; private set; }

    public void Start(string address, VideoFormat video)
    {
        Starts.Add(address);
        Videos.Add(video);
        IsRunning = true;
    }

    public Task<GameState> StateAsync(CancellationToken cancellationToken)
    {
        if (!IsRunning || !IsConnected)
            return Task.FromResult(GameState.Offline);

        var state = IsLoading ? GameState.Loading : GameState.Playing;

        return Task.FromResult(state);
    }

    public Task SendAsync(IReadOnlyList<string> commands, CancellationToken cancellationToken)
    {
        Commands.AddRange(commands);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (IsRunning)
            Stops++;

        IsRunning = false;
        IsConnected = false;

        return Task.CompletedTask;
    }
}
