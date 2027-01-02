using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;

namespace L4D2MatchStream.Hud;

public class HudReader
{
    private readonly List<HudSurvivor> survivors = [];
    private readonly List<HudInfected> infected = [];
    private readonly List<HudSpectator> spectators = [];

    // What is known of the match, and the lines of the set being read, which only count when the whole set is here.
    private List<HudLine> lines = [];
    private List<HudLine> received = [];
    private bool isReading;
    private bool isWhole;
    private int set;
    private int at;
    private int? lastSet;

    private HudMatch? match;
    private string nextTank = string.Empty;
    private int spectatorCount;
    private HudMatch? farthest;

    public HudState? Read(string line)
    {
        // Whole lines of the plugin only: what the players write on the chat has their name before it.
        if (!line.StartsWith(AppConsts.HudMarker, StringComparison.Ordinal))
            return null;

        try
        {
            var content = new HudLine(line[AppConsts.HudMarker.Length..])
            {
                At = at
            };

            return Read(content);
        }
        catch (Exception exception) when (exception is FormatException or OverflowException)
        {
            return null;
        }
    }

    // Some lines were not read: what changed in them is unknown until the next whole set.
    public void Forget()
    {
        isReading = false;
        lastSet = null;
    }

    private HudState? Read(HudLine line)
    {
        switch (line.Kind)
        {
            case AppConsts.HudStart:
            case AppConsts.HudChanges:
                Start(line);

                return null;
            case AppConsts.HudEnd:
                return End(line);
            default:
                if (isReading)
                    received.Add(line);

                return null;
        }
    }

    private void Start(HudLine line)
    {
        // An older plugin sends every line in all the sets, without a number.
        set = line.NumberOr("set", 0);
        at = line.NumberOr("at", 0);
        isWhole = line.Kind == AppConsts.HudStart;
        isReading = isWhole || set == lastSet + 1;
        received = [];

        if (!isReading)
            Forget();
    }

    private HudState? End(HudLine line)
    {
        if (!isReading)
            return null;

        if (line.NumberOr("lines", received.Count) != received.Count)
        {
            Forget();

            return null;
        }

        isReading = false;
        lastSet = set;

        if (isWhole)
            lines = received;
        else
            Change();

        return Finish();
    }

    private void Change()
    {
        foreach (var line in received)
        {
            var index = lines.FindIndex(line.IsAboutTheSameAs);

            if (index < 0)
                lines.Add(line);
            else
                lines[index] = line;
        }
    }

    private void Clear()
    {
        survivors.Clear();
        infected.Clear();
        spectators.Clear();

        match = null;
        nextTank = string.Empty;
        spectatorCount = 0;
    }

    private HudState? Finish()
    {
        Clear();

        foreach (var line in lines)
        {
            try
            {
                ReadFields(line);
            }
            catch (Exception exception) when (exception is FormatException or OverflowException)
            {
            }
        }

        if (match is null)
            return null;

        KeepFarthest(match);

        var tanks = infected
            .Where(player => player.Class == InfectedClass.Tank && player.State == InfectedState.Up)
            .ToList();

        return new HudState
        {
            Source = string.Join(AppConsts.LineEnd, lines.Select(line => line.Content)),
            Match = match with
            {
                Progress = farthest?.Progress ?? match.Progress
            },
            // The next Tank is always one of the infected of the set. Its line is the only one short enough to fit in the name of a player, so another name was not written by the plugin.
            NextTank = infected.Any(player => player.Name == nextTank) ? nextTank : string.Empty,
            Survivors = [.. survivors.Take(AppConsts.HudTeamSize)],
            Infected = [.. infected.OrderBy(player => player.IsBot).ThenBy(player => player.Id).Take(AppConsts.HudTeamSize)],
            Tank = tanks.FirstOrDefault(tank => tank.Id == match.WatchedPlayer) ?? tanks.FirstOrDefault(),
            SpectatorCount = spectatorCount,
            Spectators = [.. spectators]
        };
    }

    // The game tells where the survivors are, and they go back to fight: the way they have already made is not lost.
    private void KeepFarthest(HudMatch current)
    {
        var isSameRound = farthest?.Half == current.Half && farthest.Chapter == current.Chapter && current.Phase != HudPhase.Ready;

        if (!isSameRound || current.Progress > farthest?.Progress)
            farthest = current;
    }

    private void ReadFields(HudLine line)
    {
        switch (line.Kind)
        {
            case AppConsts.HudMatch:
                match = ReadMatch(line);
                break;
            case AppConsts.HudNextTank:
                nextTank = line.Name;
                break;
            case AppConsts.HudSurvivor:
                survivors.Add(ReadSurvivor(line));
                break;
            case AppConsts.HudInfected:
                var player = ReadInfected(line);

                // The place of a bot that died is taken by another one.
                if (!player.IsBot || player.State != InfectedState.Dead)
                    infected.Add(player);

                break;
            case AppConsts.HudSpectators:
                spectatorCount = line.Number("count");
                break;
            case AppConsts.HudSpectator:
                spectators.Add(ReadSpectator(line));
                break;
        }
    }

    private static HudMatch ReadMatch(HudLine line)
    {
        return new HudMatch
        {
            Phase = line.Choice<HudPhase>("phase"),
            Half = line.Number("half"),
            Chapter = line.Number("chapter"),
            Chapters = line.Number("chapters"),
            SurvivorScore = line.Number("survivors"),
            InfectedScore = line.Number("infected"),
            Distance = line.NumberOr("distance", 0),
            FullDistance = line.NumberOr("fulldistance", 0),
            Bonus = line.Number("bonus"),
            FullBonus = line.Number("fullbonus"),
            Progress = Math.Clamp(line.Number("progress"), 0, 100),
            Tank = line.Choice<TankPlan>("tank"),
            TankAt = line.Number("tankat"),
            WitchAt = line.Number("witchat"),
            TankControl = line.NumberOr("tankcontrol", 0),
            WatchedPlayer = line.Number("watching")
        };
    }

    private static HudSurvivor ReadSurvivor(HudLine line)
    {
        var secondary = line.Text("secondary");
        var second = line.NumberOr("dual", 0) == 1 ? secondary : string.Empty;
        string[] kit = [secondary, second, line.Text("throwable"), line.Text("kit"), line.Text("pills")];

        return new HudSurvivor
        {
            Id = line.Number(AppConsts.HudIdField),
            Name = line.Name,
            Character = line.Text("character"),
            State = line.Choice<SurvivorState>("state"),
            Health = line.Number("health"),
            HealthBuffer = line.Number("buffer"),
            Falls = line.Number("falls"),
            IsOnLastLife = line.Number("lastlife") == 1,
            Ping = line.NumberOr("ping", AppConsts.HudUnknownPing),
            Primary = line.Text("primary"),
            Kit = [.. kit.Where(item => item.Length > 0)]
        };
    }

    private static HudSpectator ReadSpectator(HudLine line)
    {
        return new HudSpectator
        {
            Place = line.Number("place"),
            Name = line.Name
        };
    }

    private HudInfected ReadInfected(HudLine line)
    {
        // The times of a line that did not change went on counting since it was written.
        var elapsed = at - line.At;
        var spawnWait = line.NumberOr("waitms", line.NumberOr("wait", 0) * 1000);
        var rechargeWait = line.NumberOr("rechargems", 0);

        return new HudInfected
        {
            Id = line.Number(AppConsts.HudIdField),
            Name = line.Name,
            IsBot = line.Number("bot") == 1,
            Class = line.Choice<InfectedClass>("class"),
            State = line.Choice<InfectedState>("state"),
            Health = line.Number("health"),
            FullHealth = line.Number("fullhealth"),
            SpawnWait = TimeSpan.FromMilliseconds(Math.Max(spawnWait - elapsed, 0)),
            RechargeWait = TimeSpan.FromMilliseconds(Math.Max(rechargeWait - elapsed, 0)),
            FullRechargeWait = TimeSpan.FromMilliseconds(line.NumberOr("fullrechargems", 0)),
            Control = line.Number("control"),
            Damage = line.NumberOr("damage", 0),
            Ping = line.NumberOr("ping", AppConsts.HudUnknownPing)
        };
    }
}
