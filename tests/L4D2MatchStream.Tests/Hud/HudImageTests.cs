using System.Runtime.InteropServices;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Settings;
using SkiaSharp;

namespace L4D2MatchStream.Tests.Hud;

// These tests draw the HUD of each situation and leave the pictures in artifacts/hud, for a person to look at: they only tell that every line of the scene was read and that a picture was made of it, not that it looks good.
[TestClass]
public class HudImageTests
{
    private const string Solution = "L4D2MatchStream.slnx";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Draws_a_normal_moment()
    {
        Draw("01-normal", [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_the_first_half()
    {
        var match = HudScene.LiveMatch.Replace("half=2", "half=1").Replace("infected=2105", "infected=1104");

        Draw("02-first-half", [match, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_survivors_ahead_in_the_score()
    {
        var match = HudScene.LiveMatch.Replace("survivors=1842", "survivors=2410").Replace("tank=flow", "tank=gone").Replace("progress=38", "progress=84");

        Draw("03-ahead", [match, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_a_tank_with_a_survivor_down_one_dead_and_one_on_the_last_life()
    {
        Draw("04-tank", [HudScene.TankMatch, HudScene.NextTank, .. HudScene.SurvivorsInTrouble, .. HudScene.InfectedWithTank]);
    }

    [TestMethod]
    public void Draws_every_survivor_on_the_last_life()
    {
        var survivors = HudScene.Survivors.Select(line => line.Replace("lastlife=0", "lastlife=1"));

        Draw("05-last-life", [HudScene.LiveMatch, HudScene.NextTank, .. survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_survivors_hanging_and_down_for_the_second_time()
    {
        var hanging = HudScene.Survivors[0].Replace("state=up|health=92", "state=hanging|health=264");
        var down = HudScene.Survivors[1].Replace("state=up|health=48|buffer=23", "state=down|health=87|buffer=0");

        Draw("06-down", [HudScene.LiveMatch, HudScene.NextTank, hanging, down, HudScene.Survivors[2], HudScene.Survivors[3], .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_the_finale_with_the_tank_of_the_event_played_by_a_bot()
    {
        var match = HudScene.LiveMatch.Replace("chapter=3", "chapter=5").Replace("tank=flow", "tank=event").Replace("progress=38", "progress=91").Replace("witchat=24", "witchat=-1");
        var tank = "infected|id=10|class=8|state=up|health=2150|fullhealth=6000|wait=0|rechargems=0|fullrechargems=0|control=-1|fire=27|damage=44|ping=-1|bot=1|name=Tank";

        Draw("07-finale", [match, .. HudScene.Survivors, .. HudScene.Infected, tank]);
    }

    [TestMethod]
    public void Draws_the_teams_while_they_get_ready()
    {
        var match = HudScene.LiveMatch.Replace("phase=live", "phase=ready").Replace("progress=38", "progress=0").Replace("distance=152", "distance=0");
        var infected = HudScene.Infected.Select(line => HudScene.Infected[3].Replace("wait=12", "wait=0").Replace("damage=57", "damage=0")[..^"Toco".Length] + line.Split(AppConsts.HudNameField)[1]);

        Draw("08-ready-up", [match, HudScene.NextTank, .. HudScene.Survivors, .. infected]);
    }

    [TestMethod]
    public void Draws_a_paused_match()
    {
        var match = HudScene.LiveMatch.Replace("phase=live", "phase=pause");

        Draw("09-pause", [match, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    [DataRow("29-one-spectator", 1, 0)]
    [DataRow("30-spectators", 7, 2)]
    [DataRow("31-many-spectators", 14, 0)]
    public void Draws_the_spectators(string name, int count, int outsideTheQueue)
    {
        Draw(name, [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected, .. HudScene.Spectators(count, outsideTheQueue)]);
    }

    [TestMethod]
    public void Draws_two_against_two()
    {
        Draw("10-two-against-two", [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors.Skip(1).Take(2), .. HudScene.Infected.Take(2)]);
    }

    [TestMethod]
    public void Draws_names_that_do_not_fit()
    {
        string[] survivorNames = ["WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW", "O Exterminador de Zumbis do Norte", "[BR] xX_Caçador_de_Tank_Xx ツ", "玩家一号玩家一号玩家一号"];
        string[] infectedNames = ["O Exterminador de Zumbis do Norte", "꧁༺ Brisa Suprema ༻꧂", "Лобо из далёкого леса", "MMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMM"];

        var survivors = HudScene.Survivors.Select((line, index) => Rename(line, survivorNames[index]));
        var infected = HudScene.InfectedWithTank.Select((line, index) => Rename(line, infectedNames[index]));

        Draw("11-long-names", [HudScene.LiveMatch, .. survivors, .. infected]);
        Draw("12-long-name-of-the-next-tank", [HudScene.LiveMatch, "next|name=" + infectedNames[0], .. survivors, Rename(HudScene.Infected[0], infectedNames[0]), .. HudScene.Infected.Skip(1)]);
    }

    [TestMethod]
    public void Draws_only_the_brand_without_a_match_to_show()
    {
        Draw("13-no-match", []);
    }

    [TestMethod]
    public void Draws_a_smaller_video()
    {
        var video = new VideoFormat
        {
            Width = 1280,
            Height = 720
        };

        Draw("14-normal-720p", [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected], video);
    }

    [TestMethod]
    public void Draws_the_camera_on_a_survivor_on_the_last_life_and_on_one_who_is_down()
    {
        var lastLife = HudScene.TankMatch.Replace("watching=2", "watching=5");
        var down = HudScene.TankMatch.Replace("watching=2", "watching=3");

        Draw("15-watched-last-life", [lastLife, .. HudScene.SurvivorsInTrouble, .. HudScene.InfectedWithTank]);
        Draw("16-watched-down", [down, .. HudScene.SurvivorsInTrouble, .. HudScene.InfectedWithTank]);
    }

    [TestMethod]
    public void Draws_the_camera_on_a_weak_tank()
    {
        var match = HudScene.TankMatch.Replace("watching=2", "watching=6");
        var tank = HudScene.LivingTank.Replace("health=4320", "health=840").Replace("control=64", "control=12");

        Draw("17-watched-tank", [match, .. HudScene.SurvivorsInTrouble, tank, .. HudScene.InfectedWithTank.Skip(1)]);
    }

    [TestMethod]
    public void Draws_the_camera_on_an_infected_on_a_ghost_and_on_the_tank_of_a_bot()
    {
        var infected = HudScene.LiveMatch.Replace("watching=3", "watching=7");
        var ghost = HudScene.LiveMatch.Replace("watching=3", "watching=8");
        var bot = HudScene.TankMatch.Replace("watching=2", "watching=10");
        var tank = HudScene.LivingTank.Replace("id=6", "id=10").Replace("control=64", "control=-1").Replace("ping=31|bot=0", "ping=-1|bot=1");

        Draw("20-watched-infected", [infected, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
        Draw("21-watched-ghost", [ghost, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
        Draw("22-watched-bot-tank", [bot, .. HudScene.Survivors, .. HudScene.Infected, tank]);
    }

    [TestMethod]
    public void Draws_the_camera_on_a_survivor_with_a_long_name_and_every_item()
    {
        var survivor = HudScene.Survivors[1].Replace("primary=smg_silenced|secondary=katana|dual=0", "primary=rifle_m60|secondary=pistol|dual=1").Replace("kit=|pills=", "kit=first_aid_kit|pills=adrenaline");

        Draw("23-watched-full", [HudScene.LiveMatch, HudScene.NextTank, HudScene.Survivors[0], Rename(survivor, "O Exterminador de Zumbis do Norte"), .. HudScene.Survivors.Skip(2), .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_the_pills_without_changing_the_color_of_the_health()
    {
        var yellow = HudScene.Survivors[0].Replace("health=92|buffer=0", "health=30|buffer=50");
        var red = HudScene.Survivors[1].Replace("health=48|buffer=23", "health=12|buffer=48");

        Draw("26-pills", [HudScene.LiveMatch, HudScene.NextTank, yellow, red, .. HudScene.Survivors.Skip(2), .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_the_picture_of_every_ghost()
    {
        var ghost = HudScene.Infected[2];
        string[] first = [ghost, ghost.Replace("id=8|class=1", "id=9|class=2"), ghost.Replace("id=8|class=1", "id=10|class=3"), ghost.Replace("id=8|class=1", "id=11|class=4")];
        string[] second = [ghost.Replace("class=1", "class=5"), ghost.Replace("id=8|class=1", "id=9|class=6")];
        var match = HudScene.LiveMatch.Replace("watching=3", "watching=8");

        Draw("27-ghosts", [match, .. HudScene.Survivors, .. first]);
        Draw("28-more-ghosts", [match, .. HudScene.Survivors, .. second]);
    }

    [TestMethod]
    public void Draws_no_player_at_the_bottom_when_the_camera_follows_nobody_alive()
    {
        var nobody = HudScene.LiveMatch.Replace("watching=3", "watching=0");
        var dead = HudScene.LiveMatch.Replace("watching=3", "watching=9");

        Draw("24-watching-nobody", [nobody, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
        Draw("25-watching-the-dead", [dead, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);

        Assert.AreSequenceEqual(File.ReadAllBytes(Path.Combine(Folder(), "24-watching-nobody.png")), File.ReadAllBytes(Path.Combine(Folder(), "25-watching-the-dead.png")));
    }

    [TestMethod]
    public void Draws_the_next_tank_while_dead_and_a_score_of_five_digits()
    {
        var match = HudScene.LiveMatch.Replace("survivors=1842", "survivors=10842").Replace("infected=2105", "infected=12488");

        Draw("18-high-score", [match, "next|name=Toco", .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_a_static_tank_and_the_lines_of_an_older_plugin()
    {
        string[] added = ["distance", "fulldistance", "tankcontrol", "dual", "damage", "ping"];
        string[] lines = [HudScene.LiveMatch.Replace("tank=flow", "tank=static"), HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected];

        var older = lines.Select(line => string.Join(AppConsts.HudFieldSeparator, line.Split(AppConsts.HudFieldSeparator).Where(field => !added.Contains(field.Split(AppConsts.HudValueSeparator)[0]))));

        Draw("19-older-plugin", [.. older]);
    }

    private static string Rename(string line, string name)
    {
        var start = line.IndexOf(AppConsts.HudNameField, StringComparison.Ordinal);

        return line[..start] + AppConsts.HudNameField + name;
    }

    private void Draw(string file, string[] lines)
    {
        var video = new VideoFormat
        {
            Width = 1920,
            Height = 1080
        };

        Draw(file, lines, video);
    }

    private void Draw(string file, string[] lines, VideoFormat video)
    {
        var settings = new HudSettings
        {
            Brand = "l4d2.com.br"
        };

        var frame = new HudFrame(video);
        var painter = new HudPainter(settings);
        var state = HudScene.Read(lines);
        var image = painter.Paint(state, frame);
        var brandOnly = painter.Paint(null, frame);
        var understood = state?.Source.Split(AppConsts.LineEnd, StringSplitOptions.RemoveEmptyEntries) ?? [];
        var path = Path.Combine(Folder(), file + ".png");

        Save(image, frame, video, path);

        TestContext.AddResultFile(path);

        // The brand is drawn even without a match: a scene that the reader refused, or that the painter left out, would still give a picture.
        Assert.AreSequenceEqual(lines, understood);
        Assert.AreEqual(lines.Length == 0, image.SequenceEqual(brandOnly));
        Assert.IsGreaterThan(0, new FileInfo(path).Length);
    }

    private static string Folder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, Solution)))
            directory = directory.Parent;

        var root = directory?.FullName ?? AppContext.BaseDirectory;
        var folder = Directory.CreateDirectory(Path.Combine(root, "artifacts", "hud"));

        return folder.FullName;
    }

    private static void Save(byte[] image, HudFrame frame, VideoFormat video, string path)
    {
        var information = new SKImageInfo(frame.Width, frame.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var top = SKRect.Create(0, 0, video.Width, frame.TopHeight);
        var bottom = SKRect.Create(0, frame.TopHeight, video.Width, frame.BottomHeight);
        var pinned = GCHandle.Alloc(image, GCHandleType.Pinned);

        using var hud = SKImage.FromPixelCopy(information, pinned.AddrOfPinnedObject(), information.RowBytes);
        using var surface = SKSurface.Create(new SKImageInfo(video.Width, video.Height));
        using var shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(video.Width, video.Height), [new SKColor(0x5E, 0x7F, 0x86), new SKColor(0x3A, 0x33, 0x2C)], SKShaderTileMode.Clamp);
        using var background = new SKPaint();

        pinned.Free();
        background.Shader = shader;

        surface.Canvas.DrawPaint(background);
        surface.Canvas.DrawImage(hud, top, top, SKSamplingOptions.Default);
        surface.Canvas.DrawImage(hud, bottom, SKRect.Create(0, video.Height - frame.BottomHeight, video.Width, frame.BottomHeight), SKSamplingOptions.Default);

        using var picture = surface.Snapshot();
        using var encoded = picture.Encode(SKEncodedImageFormat.Png, 100);
        using var file = File.Create(path);

        encoded.SaveTo(file);
    }
}
