using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Matches;

public class MatchDetector
{
    private DateTimeOffset? changingSince;

    public bool IsActive { get; private set; }

    public void Observe(BroadcastPlan? plan, ServerLive? live, DateTimeOffset now)
    {
        // A server that has not loaded its match mode yet is still the plain game, where the account that broadcasts would be given a survivor.
        var playing = plan is not null && plan.Enabled && live is not null && live.Server.State == ServerState.Online && !string.IsNullOrEmpty(live.Server.Configuration) && live.HumanPlayers() >= plan.MinimumPlayers;

        if (playing == IsActive)
        {
            changingSince = null;

            return;
        }

        changingSince ??= now;

        var seconds = IsActive ? plan?.StopAfterSeconds : plan?.StartAfterSeconds;
        var wait = TimeSpan.FromSeconds(seconds ?? 0);

        if (now - changingSince < wait)
            return;

        IsActive = playing;
        changingSince = null;
    }
}
