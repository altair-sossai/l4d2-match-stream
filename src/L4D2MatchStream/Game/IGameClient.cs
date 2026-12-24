using L4D2MatchStream.Game.Enums;

namespace L4D2MatchStream.Game;

public interface IGameClient
{
    bool IsRunning { get; }

    void Start(string address);

    Task<GameState> StateAsync(CancellationToken cancellationToken);

    Task SendAsync(IReadOnlyList<string> commands, CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}
