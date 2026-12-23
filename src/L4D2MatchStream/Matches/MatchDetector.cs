using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Matches;

public class MatchDetector(MatchSettings settings)
{
    private DateTimeOffset? changingSince;

    public bool IsActive { get; private set; }

    public void Observe(ServerLive? live, DateTimeOffset now)
    {
        var playing = live is not null && live.Server.State == ServerState.Online && live.HumanPlayers() >= settings.MinimumPlayers;

        if (playing == IsActive)
        {
            changingSince = null;

            return;
        }

        changingSince ??= now;

        var wait = IsActive ? settings.StopAfter : settings.StartAfter;

        if (now - changingSince < wait)
            return;

        IsActive = playing;
        changingSince = null;
    }
}
