using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;

namespace L4D2MatchStream.Hud;

// Counts the times down between two readings: the numbers of the game only say when each one ends, so that a second on the screen always lasts a second.
public class HudClock
{
    private readonly Dictionary<int, DateTimeOffset> spawns = [];
    private readonly Dictionary<int, DateTimeOffset> recharges = [];

    public void Follow(HudState state, DateTimeOffset now)
    {
        // The game stops its own times during a pause.
        if (state.Match.Phase != HudPhase.Live)
        {
            spawns.Clear();
            recharges.Clear();

            return;
        }

        foreach (var infected in state.InfectedRows)
        {
            Follow(spawns, infected.Id, infected.SpawnWait, now);
            Follow(recharges, infected.Id, infected.RechargeWait, now);
        }
    }

    public HudState Advance(HudState state, DateTimeOffset now)
    {
        return state with
        {
            Infected = [.. state.Infected.Select(infected => Advance(infected, now))],
            Tank = state.Tank is null ? null : Advance(state.Tank, now)
        };
    }

    private HudInfected Advance(HudInfected infected, DateTimeOffset now)
    {
        return infected with
        {
            SpawnWait = spawns.TryGetValue(infected.Id, out var spawn) ? spawn - now : infected.SpawnWait,
            RechargeWait = recharges.TryGetValue(infected.Id, out var recharge) ? recharge - now : infected.RechargeWait
        };
    }

    private static void Follow(Dictionary<int, DateTimeOffset> ends, int id, TimeSpan wait, DateTimeOffset now)
    {
        if (wait <= TimeSpan.Zero)
        {
            ends.Remove(id);

            return;
        }

        var end = now + wait;

        // A small difference is only the way from the game to here, and following it would make the number jump.
        if (!ends.TryGetValue(id, out var known) || (end - known).Duration() > AppConsts.HudClockTolerance)
            ends[id] = end;
    }
}
