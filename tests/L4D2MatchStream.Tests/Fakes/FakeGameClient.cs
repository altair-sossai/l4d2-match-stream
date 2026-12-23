using L4D2MatchStream.Game;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeGameClient : IGameClient
{
    public bool IsRunning { get; set; }

    public bool IsConnected { get; set; }

    public List<string> Starts { get; } = [];

    public List<string> Commands { get; } = [];

    public int Stops { get; private set; }

    public void Start(string address)
    {
        Starts.Add(address);
        IsRunning = true;
    }

    public Task<bool> IsConnectedAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(IsRunning && IsConnected);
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
