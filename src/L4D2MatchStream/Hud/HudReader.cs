using System.Text;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;

namespace L4D2MatchStream.Hud;

public class HudReader
{
    private readonly StringBuilder source = new();
    private readonly List<HudSurvivor> survivors = [];
    private readonly List<HudInfected> infected = [];

    private HudMatch? match;
    private string nextTank = string.Empty;
    private HudMatch? farthest;

    public HudState? Read(string line)
    {
        // Whole lines of the plugin only: what the players write on the chat has their name before it.
        if (!line.StartsWith(AppConsts.HudMarker, StringComparison.Ordinal))
            return null;

        var content = line[AppConsts.HudMarker.Length..];

        if (content == AppConsts.HudStart)
        {
            Clear();

            return null;
        }

        if (content == AppConsts.HudEnd)
            return Finish();

        try
        {
            ReadFields(new HudLine(content));

            source.Append(content).Append(AppConsts.LineEnd);
        }
        catch (Exception exception) when (exception is FormatException or OverflowException)
        {
        }

        return null;
    }

    private void Clear()
    {
        source.Clear();
        survivors.Clear();
        infected.Clear();

        match = null;
        nextTank = string.Empty;
    }

    private HudState? Finish()
    {
        if (match is null)
            return null;

        KeepFarthest(match);

        var tanks = infected
            .Where(player => player.Class == InfectedClass.Tank && player.State == InfectedState.Up)
            .ToList();

        var state = new HudState
        {
            Source = source.ToString(),
            Match = match with
            {
                Progress = farthest?.Progress ?? match.Progress
            },
            // The next Tank is always one of the infected of the set. Its line is the only one short enough to fit in the name of a player, so another name was not written by the plugin.
            NextTank = infected.Any(player => player.Name == nextTank) ? nextTank : string.Empty,
            Survivors = [.. survivors.Take(AppConsts.HudTeamSize)],
            Infected = [.. infected.OrderBy(player => player.IsBot).ThenBy(player => player.Id).Take(AppConsts.HudTeamSize)],
            Tank = tanks.FirstOrDefault(tank => tank.Id == match.WatchedPlayer) ?? tanks.FirstOrDefault()
        };

        Clear();

        return state;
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
            Id = line.Number("id"),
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

    private static HudInfected ReadInfected(HudLine line)
    {
        return new HudInfected
        {
            Id = line.Number("id"),
            Name = line.Name,
            IsBot = line.Number("bot") == 1,
            Class = line.Choice<InfectedClass>("class"),
            State = line.Choice<InfectedState>("state"),
            Health = line.Number("health"),
            FullHealth = line.Number("fullhealth"),
            SpawnWait = TimeSpan.FromMilliseconds(line.NumberOr("waitms", line.Number("wait") * 1000)),
            RechargeWait = TimeSpan.FromMilliseconds(line.NumberOr("rechargems", 0)),
            FullRechargeWait = TimeSpan.FromMilliseconds(line.NumberOr("fullrechargems", 0)),
            Control = line.Number("control"),
            Damage = line.NumberOr("damage", 0),
            Ping = line.NumberOr("ping", AppConsts.HudUnknownPing)
        };
    }
}
