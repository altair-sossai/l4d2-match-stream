using L4D2MatchStream.Hud;
using L4D2MatchStream.Hud.Enums;
using L4D2MatchStream.Hud.Models;

namespace L4D2MatchStream.Tests.Hud;

[TestClass]
public class HudReaderTests
{
    [TestMethod]
    public void Reads_a_whole_set_of_lines()
    {
        var state = HudScene.Read([HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);

        Assert.IsNotNull(state);
        Assert.AreEqual(HudPhase.Live, state.Match.Phase);
        Assert.AreEqual(1842, state.Match.SurvivorScore);
        Assert.AreEqual(TankPlan.Flow, state.Match.Tank);
        Assert.AreEqual("Kaiju", state.NextTank);
        Assert.HasCount(4, state.Survivors);
        Assert.HasCount(4, state.Infected);
        Assert.AreEqual("Falcão", state.Survivors[0].Name);
        CollectionAssert.AreEqual(new[] { "katana", "pipe_bomb" }, state.Survivors[1].Kit.ToArray());
        Assert.IsTrue(state.Survivors[2].IsOnLastLife);
        Assert.AreEqual(InfectedClass.Charger, state.Infected[1].Class);
        Assert.AreEqual(0.45f, state.Infected[1].RechargeShare);
        Assert.AreEqual(142, state.Infected[1].Damage);
        Assert.AreEqual(140, state.Infected[2].Ping);
        Assert.AreEqual(42, state.Survivors[1].Ping);
        Assert.AreEqual(152, state.Match.Distance);
        Assert.AreEqual(400, state.Match.FullDistance);
    }

    [TestMethod]
    public void Shows_a_pair_of_pistols_twice()
    {
        var state = HudScene.Read(HudScene.LiveMatch, HudScene.Survivors[0], HudScene.Survivors[0].Replace("dual=1", "dual=0"));

        Assert.IsNotNull(state);
        CollectionAssert.AreEqual(new[] { "pistol", "pistol", "pain_pills" }, state.Survivors[0].Kit.ToArray());
        CollectionAssert.AreEqual(new[] { "pistol", "pain_pills" }, state.Survivors[1].Kit.ToArray());
    }

    [TestMethod]
    public void Reads_the_lines_of_an_older_plugin()
    {
        var match = HudScene.LiveMatch.Replace("|distance=152|fulldistance=400", string.Empty).Replace("|tankcontrol=0", string.Empty);
        var survivor = HudScene.Survivors[1].Replace("|dual=0", string.Empty).Replace("|ping=42", string.Empty);
        var infected = HudScene.Infected[0].Replace("|damage=118|ping=31", string.Empty).Replace("rechargems=0|fullrechargems=0", "ability=6");
        var state = HudScene.Read(match, survivor, infected);

        Assert.IsNotNull(state);
        Assert.AreEqual(0, state.Match.FullDistance);
        Assert.AreEqual(AppConsts.HudUnknownPing, state.Survivors[0].Ping);
        Assert.AreEqual(0, state.Infected[0].Damage);
        Assert.IsFalse(state.Infected[0].IsRecharging);
    }

    [TestMethod]
    public void Recharges_the_ability_of_whoever_is_on_the_map_and_drives_no_tank()
    {
        var charger = HudScene.Infected[1];
        var ready = charger.Replace("rechargems=5400", "rechargems=0");
        var ghost = charger.Replace("state=up", "state=ghost");
        var tank = HudScene.LivingTank.Replace("rechargems=0|fullrechargems=0", "rechargems=5400|fullrechargems=12000");
        var state = HudScene.Read(HudScene.LiveMatch, charger, ready, ghost, tank);

        Assert.IsNotNull(state);
        CollectionAssert.AreEqual(new[] { false, true, false, false }, state.Infected.Select(infected => infected.IsRecharging).ToArray());
    }

    [TestMethod]
    public void Takes_the_name_as_it_is()
    {
        var survivor = HudScene.Survivors[0].Replace("Falcão", "a|state=dead|name=b");
        var state = HudScene.Read(HudScene.LiveMatch, survivor);

        Assert.IsNotNull(state);
        Assert.AreEqual("a|state=dead|name=b", state.Survivors[0].Name);
        Assert.AreEqual(SurvivorState.Up, state.Survivors[0].State);
    }

    [TestMethod]
    [DataRow("Falcão : L4D2HUD:end")]
    [DataRow("*DEAD* Falcão : L4D2HUD:end")]
    [DataRow(" L4D2HUD:end")]
    [DataRow("L4D2HUD:end : hello")]
    [DataRow("")]
    public void Ignores_what_players_write(string line)
    {
        var reader = new HudReader();

        reader.Read(AppConsts.HudMarker + AppConsts.HudStart);
        reader.Read(AppConsts.HudMarker + HudScene.LiveMatch);

        Assert.IsNull(reader.Read(line));
        Assert.IsNotNull(reader.Read(AppConsts.HudMarker + AppConsts.HudEnd));
    }

    // The game writes the name of who talks, a space, and then the message: a name that starts as the lines of the plugin do makes the whole line look like one of them.
    [TestMethod]
    [DataRow("match|x= : |phase=live|half=2|chapter=3|chapters=5|survivors=0|infected=9999|bonus=0|fullbonus=0|progress=0|tank=none|tankat=0|witchat=0|watching=0")]
    [DataRow("survivor|x= : |id=9|character=coach|state=up|health=92|buffer=0|falls=0|lastlife=0|primary=|secondary=|throwable=|kit=|pills=|name=Fake")]
    [DataRow("infected|x= : |id=10|class=8|state=up|health=6000|fullhealth=6000|wait=0|control=50|bot=0|name=Fake")]
    public void Ignores_a_line_that_starts_with_the_name_of_a_player(string line)
    {
        var state = HudScene.Read([HudScene.LiveMatch, .. HudScene.Survivors.Take(3), .. HudScene.Infected.Take(3), line]);

        Assert.IsNotNull(state);
        Assert.AreEqual(2105, state.Match.InfectedScore);
        Assert.HasCount(3, state.Survivors);
        Assert.HasCount(3, state.Infected);
        Assert.IsNull(state.Tank);
    }

    [TestMethod]
    [DataRow("Kaiju", "Kaiju")]
    [DataRow("Kaiju : hello", "")]
    [DataRow(" : hello", "")]
    public void Names_only_one_of_the_infected_as_the_next_tank(string name, string expected)
    {
        var state = HudScene.Read([HudScene.LiveMatch, AppConsts.HudNextTank + AppConsts.HudNameField + name, .. HudScene.Infected]);

        Assert.IsNotNull(state);
        Assert.AreEqual(expected, state.NextTank);
    }

    [TestMethod]
    [DataRow("survivor|id=2|name=Falcão")]
    [DataRow("survivor|id=many|character=coach|state=up|health=92|buffer=0|falls=0|lastlife=0|primary=|secondary=|throwable=|kit=|pills=|name=Falcão")]
    [DataRow("survivor|id=2|character=coach|state=flying|health=92|buffer=0|falls=0|lastlife=0|primary=|secondary=|throwable=|kit=|pills=|name=Falcão")]
    [DataRow("survivor|id=2|character=coach|state=up|health=99999999999|buffer=0|falls=0|lastlife=0|primary=|secondary=|throwable=|kit=|pills=|name=Falcão")]
    public void Leaves_out_a_line_it_does_not_understand(string line)
    {
        var state = HudScene.Read(HudScene.LiveMatch, line, HudScene.Survivors[1]);

        Assert.IsNotNull(state);
        Assert.HasCount(1, state.Survivors);
        Assert.AreEqual("Nina", state.Survivors[0].Name);
    }

    [TestMethod]
    public void Gives_nothing_without_the_line_of_the_match()
    {
        var state = HudScene.Read(HudScene.Survivors);

        Assert.IsNull(state);
    }

    [TestMethod]
    public void Starts_again_when_a_set_was_cut_in_the_middle()
    {
        var reader = new HudReader();

        reader.Read(AppConsts.HudMarker + AppConsts.HudStart);
        reader.Read(AppConsts.HudMarker + HudScene.LiveMatch);
        reader.Read(AppConsts.HudMarker + HudScene.Survivors[0]);
        reader.Read(AppConsts.HudMarker + AppConsts.HudStart);
        reader.Read(AppConsts.HudMarker + HudScene.LiveMatch);

        var state = reader.Read(AppConsts.HudMarker + AppConsts.HudEnd);

        Assert.IsNotNull(state);
        Assert.HasCount(0, state.Survivors);
    }

    [TestMethod]
    public void Shows_players_before_bots_and_no_dead_bot()
    {
        var bot = HudScene.Infected[0].Replace("id=6", "id=1").Replace("bot=0", "bot=1");
        var deadBot = HudScene.Infected[3].Replace("bot=0", "bot=1");
        var state = HudScene.Read(HudScene.LiveMatch, bot, deadBot, HudScene.Infected[1], HudScene.Infected[2]);

        Assert.IsNotNull(state);
        CollectionAssert.AreEqual(new[] { 7, 8, 1 }, state.Infected.Select(infected => infected.Id).ToArray());
    }

    [TestMethod]
    public void Follows_the_tank_the_camera_shows()
    {
        var other = HudScene.LivingTank.Replace("id=6", "id=2");
        var watched = HudScene.Read(HudScene.TankMatch.Replace("watching=2", "watching=6"), other, HudScene.LivingTank);
        var notWatched = HudScene.Read(HudScene.TankMatch.Replace("watching=2", "watching=9"), other, HudScene.LivingTank);

        Assert.AreEqual(6, watched?.Tank?.Id);
        Assert.AreEqual(2, notWatched?.Tank?.Id);
    }

    [TestMethod]
    public void Finds_the_tank_of_a_bot_besides_a_whole_team()
    {
        var tank = HudScene.LivingTank.Replace("id=6", "id=10").Replace("bot=0", "bot=1");
        var state = HudScene.Read([HudScene.TankMatch, .. HudScene.Infected, tank]);

        Assert.IsNotNull(state);
        Assert.HasCount(4, state.Infected);
        Assert.AreEqual(10, state.Tank?.Id);
        Assert.HasCount(5, state.InfectedRows);
    }

    [TestMethod]
    public void Has_no_tank_when_it_is_dead()
    {
        var tank = HudScene.LivingTank.Replace("state=up", "state=dead");
        var state = HudScene.Read(HudScene.TankMatch, tank);

        Assert.IsNotNull(state);
        Assert.IsNull(state.Tank);
    }

    [TestMethod]
    [DataRow("progress=30", 38)]
    [DataRow("progress=45", 45)]
    [DataRow("progress=30|phase=pause", 38)]
    [DataRow("progress=30|phase=over", 38)]
    [DataRow("progress=3|phase=ready", 3)]
    [DataRow("progress=3|half=1", 3)]
    [DataRow("progress=3|chapter=4", 3)]
    public void The_way_already_made_is_only_lost_in_a_new_round(string changes, int expected)
    {
        var reader = new HudReader();
        var next = changes.Split(AppConsts.HudFieldSeparator).Aggregate(HudScene.LiveMatch, Change);

        ReadMatch(reader, HudScene.LiveMatch);

        var state = ReadMatch(reader, next);

        Assert.AreEqual(expected, state?.Match.Progress);
    }

    [TestMethod]
    public void Reads_the_spectators_in_the_order_of_the_queue()
    {
        var state = HudScene.Read([HudScene.LiveMatch, .. HudScene.Spectators(3, 1)]);

        Assert.IsNotNull(state);
        Assert.AreEqual(3, state.SpectatorCount);
        CollectionAssert.AreEqual(new[] { 1, 2, 0 }, state.Spectators.Select(spectator => spectator.Place).ToArray());
        Assert.AreEqual("Bruxo ★", state.Spectators[1].Name);
    }

    [TestMethod]
    public void Changes_only_the_lines_that_came()
    {
        var reader = new HudReader();

        ReadSet(reader, "start|set=0|at=1000", [HudScene.LiveMatch, .. HudScene.Survivors, .. HudScene.Infected, .. HudScene.Spectators(2)]);

        var state = ReadSet(reader, "changes|set=1|at=1500", [HudScene.Survivors[1].Replace("health=48", "health=12")]);

        Assert.IsNotNull(state);
        CollectionAssert.AreEqual(new[] { 92, 12, 1, 100 }, state.Survivors.Select(survivor => survivor.Health).ToArray());
        Assert.HasCount(4, state.Infected);
        Assert.AreEqual(2, state.SpectatorCount);
        Assert.AreEqual(1842, state.Match.SurvivorScore);
    }

    [TestMethod]
    public void Keeps_counting_the_times_of_a_line_that_did_not_change()
    {
        var reader = new HudReader();

        ReadSet(reader, "start|set=0|at=1000", [HudScene.LiveMatch, .. HudScene.Infected]);

        var state = ReadSet(reader, "changes|set=1|at=3500", []);

        Assert.IsNotNull(state);
        Assert.AreEqual(TimeSpan.FromSeconds(9.5), state.Infected[3].SpawnWait);
        Assert.AreEqual(TimeSpan.FromSeconds(2.9), state.Infected[1].RechargeWait);
        Assert.AreEqual(TimeSpan.Zero, state.Infected[0].RechargeWait);
    }

    [TestMethod]
    public void Takes_the_wait_of_the_plugin_that_sends_no_whole_seconds()
    {
        var state = HudScene.Read(HudScene.LiveMatch, HudScene.Infected[3].Replace("|wait=12", "|waitms=7250"));

        Assert.AreEqual(TimeSpan.FromSeconds(7.25), state?.Infected[0].SpawnWait);
    }

    [TestMethod]
    public void Waits_for_a_whole_set_after_one_was_lost()
    {
        var reader = new HudReader();

        ReadSet(reader, "start|set=0|at=0", [HudScene.LiveMatch]);

        Assert.IsNull(ReadSet(reader, "changes|set=2|at=1000", []));
        Assert.IsNull(ReadSet(reader, "changes|set=3|at=1500", []));
        Assert.IsNotNull(ReadSet(reader, "start|set=0|at=2000", [HudScene.LiveMatch]));
        Assert.IsNotNull(ReadSet(reader, "changes|set=1|at=2500", []));
    }

    [TestMethod]
    public void Waits_for_a_whole_set_after_a_line_was_lost()
    {
        var reader = new HudReader();

        ReadSet(reader, "start|set=0|at=0", [HudScene.LiveMatch]);

        Assert.IsNull(ReadSet(reader, "changes|set=1|at=500", [HudScene.Survivors[0]], 2));
        Assert.IsNull(ReadSet(reader, "changes|set=2|at=1000", []));
        Assert.IsNotNull(ReadSet(reader, "start|set=0|at=1500", [HudScene.LiveMatch]));
    }

    [TestMethod]
    public void Waits_for_a_whole_set_when_it_starts_in_the_middle()
    {
        var reader = new HudReader();

        Assert.IsNull(ReadSet(reader, "changes|set=4|at=2000", [HudScene.LiveMatch]));

        ReadSet(reader, "start|set=0|at=2500", [HudScene.LiveMatch]);
        reader.Forget();

        Assert.IsNull(ReadSet(reader, "changes|set=1|at=3000", []));
    }

    [TestMethod]
    public void Ignores_a_line_outside_a_set()
    {
        var reader = new HudReader();

        ReadSet(reader, "start|set=0|at=0", [HudScene.LiveMatch]);
        reader.Read(AppConsts.HudMarker + "spectator|place=1|name=Fake : hello");

        var state = ReadSet(reader, "changes|set=1|at=500", []);

        Assert.IsNotNull(state);
        Assert.HasCount(0, state.Spectators);
    }

    private static HudState? ReadSet(HudReader reader, string start, string[] lines)
    {
        return ReadSet(reader, start, lines, lines.Length);
    }

    private static HudState? ReadSet(HudReader reader, string start, string[] lines, int count)
    {
        reader.Read(AppConsts.HudMarker + start);

        foreach (var line in lines)
            reader.Read(AppConsts.HudMarker + line);

        return reader.Read($"{AppConsts.HudMarker}{AppConsts.HudEnd}|lines={count}");
    }

    private static HudState? ReadMatch(HudReader reader, string match)
    {
        reader.Read(AppConsts.HudMarker + AppConsts.HudStart);
        reader.Read(AppConsts.HudMarker + match);

        return reader.Read(AppConsts.HudMarker + AppConsts.HudEnd);
    }

    private static string Change(string line, string field)
    {
        var name = field.Split(AppConsts.HudValueSeparator)[0] + AppConsts.HudValueSeparator;
        var fields = line.Split(AppConsts.HudFieldSeparator).Select(current => current.StartsWith(name, StringComparison.Ordinal) ? field : current);

        return string.Join(AppConsts.HudFieldSeparator, fields);
    }
}
