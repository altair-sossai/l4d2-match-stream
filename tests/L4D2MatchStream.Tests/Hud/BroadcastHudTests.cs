using System.Text;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Hud;

[TestClass]
public class BroadcastHudTests
{
    private static readonly VideoFormat Video = new()
    {
        Width = 1280,
        Height = 720
    };

    private readonly FakeTimeProvider time = new(Clock.Start);
    private readonly string folder = Directory.CreateTempSubdirectory("broadcast-hud-").FullName;

    private string GameLog => Path.Combine(folder, "console.log");

    private string Image => Path.Combine(folder, "hud.raw");

    [TestCleanup]
    public void Cleanup()
    {
        Directory.Delete(folder, true);
    }

    [TestMethod]
    public void Leaves_an_image_of_the_right_size_before_the_capture_starts()
    {
        var hud = Create(true);

        Assert.IsTrue(hud.Start(Video));
        Assert.AreEqual(1280 * 284 * 4, new FileInfo(Image).Length);
    }

    [TestMethod]
    public void Does_nothing_when_it_is_off()
    {
        var hud = Create(false);

        Assert.IsFalse(hud.Start(Video));

        hud.Refresh();

        Assert.IsFalse(File.Exists(Image));
    }

    [TestMethod]
    public void Says_that_there_is_no_hud_when_the_image_cannot_be_written()
    {
        Directory.CreateDirectory(Image);

        var hud = Create(true);

        Assert.IsFalse(hud.Start(Video));
    }

    [TestMethod]
    public void Draws_what_the_game_writes_after_it_started()
    {
        Write(HudScene.LiveMatch);

        var hud = Create(true);

        hud.Start(Video);

        var empty = File.ReadAllBytes(Image);

        hud.Refresh();

        CollectionAssert.AreEqual(empty, File.ReadAllBytes(Image));

        Write(HudScene.LiveMatch);
        hud.Refresh();

        CollectionAssert.AreNotEqual(empty, File.ReadAllBytes(Image));
    }

    [TestMethod]
    public void Waits_for_the_end_of_a_line_that_is_being_written()
    {
        var hud = Create(true);

        hud.Start(Video);

        var empty = File.ReadAllBytes(Image);
        var whole = Lines(HudScene.LiveMatch);
        var half = whole.Length / 2;

        File.AppendAllText(GameLog, whole[..half]);
        hud.Refresh();

        CollectionAssert.AreEqual(empty, File.ReadAllBytes(Image));

        File.AppendAllText(GameLog, whole[half..]);
        hud.Refresh();

        CollectionAssert.AreNotEqual(empty, File.ReadAllBytes(Image));
    }

    [TestMethod]
    public void Draws_only_when_something_changed()
    {
        var hud = Create(true);

        hud.Start(Video);
        Write(HudScene.LiveMatch);
        hud.Refresh();

        var written = DateTime.UnixEpoch;

        File.SetLastWriteTimeUtc(Image, written);
        Write(HudScene.LiveMatch);
        hud.Refresh();

        Assert.AreEqual(written, File.GetLastWriteTimeUtc(Image));

        Write(HudScene.LiveMatch.Replace("progress=38", "progress=39"));
        hud.Refresh();

        Assert.AreNotEqual(written, File.GetLastWriteTimeUtc(Image));
    }

    [TestMethod]
    public void Moves_the_recharge_between_two_readings()
    {
        var hud = Create(true);

        hud.Start(Video);
        Write(HudScene.LiveMatch, HudScene.Infected[1]);
        hud.Refresh();

        var read = File.ReadAllBytes(Image);

        time.Advance(Clock.Second);
        hud.Refresh();

        CollectionAssert.AreNotEqual(read, File.ReadAllBytes(Image));
    }

    [TestMethod]
    public void Takes_old_numbers_off_the_screen()
    {
        var hud = Create(true);

        hud.Start(Video);

        var empty = File.ReadAllBytes(Image);

        Write(HudScene.LiveMatch);
        hud.Refresh();
        time.Advance(AppConsts.HudStateLifetime + Clock.Second);
        hud.Refresh();

        CollectionAssert.AreEqual(empty, File.ReadAllBytes(Image));
    }

    [TestMethod]
    public void Follows_the_new_file_of_a_game_that_started_again()
    {
        var hud = Create(true);

        hud.Start(Video);

        var empty = File.ReadAllBytes(Image);

        File.WriteAllText(GameLog, new string('x', 5000) + "\n");
        hud.Refresh();
        File.Delete(GameLog);
        Write(HudScene.LiveMatch);
        hud.Refresh();

        CollectionAssert.AreNotEqual(empty, File.ReadAllBytes(Image));
    }

    private BroadcastHud Create(bool isEnabled)
    {
        var settings = new HudSettings
        {
            Enabled = isEnabled,
            GameLog = GameLog,
            Image = Image
        };

        var painter = new HudPainter(settings);

        return new BroadcastHud(settings, painter, time, NullLogger<BroadcastHud>.Instance);
    }

    private static string Lines(params string[] lines)
    {
        string[] whole = [AppConsts.HudStart, .. lines, AppConsts.HudEnd];
        var text = new StringBuilder();

        foreach (var line in whole)
            text.Append(AppConsts.HudMarker).Append(line).Append("\r\n");

        return text.ToString();
    }

    private void Write(params string[] lines)
    {
        File.AppendAllText(GameLog, Lines(lines));
    }
}
