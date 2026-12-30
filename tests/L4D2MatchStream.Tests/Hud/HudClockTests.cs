using System.Globalization;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Hud.Models;
using L4D2MatchStream.Tests.Fakes;

namespace L4D2MatchStream.Tests.Hud;

[TestClass]
public class HudClockTests
{
    private readonly HudClock clock = new();

    [TestMethod]
    public void Shows_every_second_for_a_whole_second_when_the_readings_come_late()
    {
        int[] delays = [20, 180, 60, 0, 140, 90, 10, 170];
        var statuses = new List<string>();
        var state = Dead(8000);

        for (var tick = 0; tick < 70; tick++)
        {
            var now = Clock.Start + tick * AppConsts.HudRefreshInterval;

            if (tick % 5 == 0)
            {
                state = Dead(8000 - tick * 100 + delays[tick / 5 % delays.Length]);
                clock.Follow(state, now);
            }

            var advanced = clock.Advance(state, now);

            statuses.Add(advanced.Infected[0].Status);
        }

        var seconds = statuses.GroupBy(status => status).Skip(1).SkipLast(1).ToList();

        Assert.HasCount(6, seconds);
        Assert.IsTrue(seconds.All(second => second.Count() == 10));
    }

    [TestMethod]
    public void Counts_down_without_a_new_reading()
    {
        var state = HudScene.Read(HudScene.LiveMatch, HudScene.Infected[1]);

        Assert.IsNotNull(state);

        clock.Follow(state, Clock.Start);

        var later = clock.Advance(state, Clock.Start + 3 * Clock.Second);
        var over = clock.Advance(state, Clock.Start + 6 * Clock.Second);

        Assert.AreEqual(0.2f, later.Infected[0].RechargeShare);
        Assert.IsFalse(over.Infected[0].IsRecharging);
    }

    [TestMethod]
    public void Follows_a_time_that_really_changed()
    {
        clock.Follow(Dead(8000), Clock.Start);

        var changed = Dead(15000);

        clock.Follow(changed, Clock.Start + Clock.Second);

        var advanced = clock.Advance(changed, Clock.Start + Clock.Second);

        Assert.AreEqual("SPAWNING 15", advanced.Infected[0].Status);
    }

    [TestMethod]
    public void Stops_the_times_in_a_pause()
    {
        var paused = Dead(8000, "pause");

        clock.Follow(Dead(8000), Clock.Start);
        clock.Follow(paused, Clock.Start);

        var advanced = clock.Advance(paused, Clock.Start + 4 * Clock.Second);

        Assert.AreEqual("SPAWNING 8", advanced.Infected[0].Status);
    }

    [TestMethod]
    public void Keeps_the_tank_of_a_bot_on_a_single_row()
    {
        var tank = HudScene.LivingTank.Replace("bot=0", "bot=1");
        var state = HudScene.Read(HudScene.LiveMatch, tank, HudScene.Infected[1]);

        Assert.IsNotNull(state);

        clock.Follow(state, Clock.Start);

        var advanced = clock.Advance(state, Clock.Start + Clock.Second);

        Assert.HasCount(2, advanced.InfectedRows);
    }

    private static HudState Dead(int wait, string phase = "live")
    {
        var match = HudScene.LiveMatch.Replace("phase=live", $"phase={phase}");
        var infected = HudScene.Infected[3].Replace("wait=12|", string.Create(CultureInfo.InvariantCulture, $"wait={wait / 1000}|waitms={wait}|"));

        return HudScene.Read(match, infected) ?? throw new InvalidOperationException("The scene has no match.");
    }
}
