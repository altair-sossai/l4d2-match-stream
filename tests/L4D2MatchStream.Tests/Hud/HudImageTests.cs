using System.Runtime.InteropServices;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Settings;
using SkiaSharp;

namespace L4D2MatchStream.Tests.Hud;

// These tests draw the HUD of each situation and leave the pictures in artifacts/hud, for a person to look at: they only tell that a picture was made, not that it looks good.
[TestClass]
public class HudImageTests
{
    private const string Solution = "L4D2MatchStream.slnx";
    private const string Campaign = "Dark Carnival";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Draws_a_normal_moment()
    {
        Draw("01-normal", Campaign, [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_the_first_half()
    {
        var match = HudScene.LiveMatch.Replace("half=2", "half=1").Replace("infected=2105", "infected=1104");

        Draw("02-first-half", Campaign, [match, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_survivors_ahead_in_the_score()
    {
        var match = HudScene.LiveMatch.Replace("survivors=1842", "survivors=2410").Replace("tank=flow", "tank=gone").Replace("progress=38", "progress=84");

        Draw("03-ahead", Campaign, [match, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_a_tank_with_a_survivor_down_one_dead_and_one_on_the_last_life()
    {
        Draw("04-tank", Campaign, [HudScene.TankMatch, HudScene.NextTank, .. HudScene.SurvivorsInTrouble, .. HudScene.InfectedWithTank]);
    }

    [TestMethod]
    public void Draws_every_survivor_on_the_last_life()
    {
        var survivors = HudScene.Survivors.Select(line => line.Replace("lastlife=0", "lastlife=1"));

        Draw("05-last-life", Campaign, [HudScene.LiveMatch, HudScene.NextTank, .. survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_survivors_hanging_and_down_for_the_second_time()
    {
        var hanging = HudScene.Survivors[0].Replace("state=up|health=92", "state=hanging|health=264");
        var down = HudScene.Survivors[1].Replace("state=up|health=48|buffer=23", "state=down|health=87|buffer=0");

        Draw("06-down", Campaign, [HudScene.LiveMatch, HudScene.NextTank, hanging, down, HudScene.Survivors[2], HudScene.Survivors[3], .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_the_finale_with_the_tank_of_the_event_played_by_a_bot()
    {
        var match = HudScene.LiveMatch.Replace("chapter=3", "chapter=5").Replace("tank=flow", "tank=event").Replace("progress=38", "progress=91").Replace("witchat=24", "witchat=-1");
        var tank = "infected|id=10|class=8|state=up|health=2150|fullhealth=6000|wait=0|ability=0|control=-1|fire=27|bot=1|name=Tank";

        Draw("07-finale", "The Parish", [match, .. HudScene.Survivors, .. HudScene.Infected, tank]);
    }

    [TestMethod]
    public void Draws_only_the_top_while_the_teams_get_ready()
    {
        var match = HudScene.LiveMatch.Replace("phase=live", "phase=ready").Replace("progress=38", "progress=0");

        Draw("08-ready-up", Campaign, [match, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_only_the_top_while_the_match_is_paused()
    {
        var match = HudScene.LiveMatch.Replace("phase=live", "phase=pause");

        Draw("09-pause", Campaign, [match, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_two_against_two()
    {
        Draw("10-two-against-two", Campaign, [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors.Skip(1).Take(2), .. HudScene.Infected.Take(2)]);
    }

    [TestMethod]
    public void Draws_names_that_do_not_fit()
    {
        string[] survivorNames = ["WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW", "O Exterminador de Zumbis do Norte", "[BR] xX_Caçador_de_Tank_Xx ツ", "玩家一号玩家一号玩家一号"];
        string[] infectedNames = ["O Exterminador de Zumbis do Norte", "꧁༺ Brisa Suprema ༻꧂", "Лобо из далёкого леса", "MMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMM"];

        var survivors = HudScene.Survivors.Select((line, index) => Rename(line, survivorNames[index]));
        var infected = HudScene.InfectedWithTank.Select((line, index) => Rename(line, infectedNames[index]));

        Draw("11-long-names", "The Last Stand of the Longest Campaign Name", [HudScene.LiveMatch, .. survivors, .. infected]);
        Draw("12-long-name-of-the-next-tank", Campaign, [HudScene.LiveMatch, "next|name=" + infectedNames[0], .. survivors, .. HudScene.Infected]);
    }

    [TestMethod]
    public void Draws_only_the_brand_without_a_match_to_show()
    {
        Draw("13-no-match", Campaign, []);
    }

    [TestMethod]
    public void Draws_a_smaller_video()
    {
        var video = new VideoFormat
        {
            Width = 1280,
            Height = 720
        };

        Draw("14-normal-720p", Campaign, [HudScene.LiveMatch, HudScene.NextTank, .. HudScene.Survivors, .. HudScene.Infected], video);
    }

    private static string Rename(string line, string name)
    {
        var start = line.IndexOf(AppConsts.HudNameField, StringComparison.Ordinal);

        return line[..start] + AppConsts.HudNameField + name;
    }

    private void Draw(string file, string campaign, string[] lines)
    {
        var video = new VideoFormat
        {
            Width = 1920,
            Height = 1080
        };

        Draw(file, campaign, lines, video);
    }

    private void Draw(string file, string campaign, string[] lines, VideoFormat video)
    {
        var settings = new HudSettings
        {
            Brand = "l4d2.com.br"
        };

        var frame = new HudFrame(video);
        var painter = new HudPainter(settings);
        var state = HudScene.Read(lines);
        var image = painter.Paint(state, campaign, frame);
        var path = Path.Combine(Folder(), file + ".png");

        Save(image, frame, video, path);

        TestContext.AddResultFile(path);

        Assert.IsTrue(image.Any(value => value > 0));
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
        var top = SKRect.Create(0, 0, video.Width, frame.BandHeight);
        var bottom = SKRect.Create(0, frame.BandHeight, video.Width, frame.BandHeight);
        var pinned = GCHandle.Alloc(image, GCHandleType.Pinned);

        using var hud = SKImage.FromPixelCopy(information, pinned.AddrOfPinnedObject(), information.RowBytes);
        using var surface = SKSurface.Create(new SKImageInfo(video.Width, video.Height));
        using var shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(video.Width, video.Height), [new SKColor(0x5E, 0x7F, 0x86), new SKColor(0x3A, 0x33, 0x2C)], SKShaderTileMode.Clamp);
        using var background = new SKPaint();

        pinned.Free();
        background.Shader = shader;

        surface.Canvas.DrawPaint(background);
        surface.Canvas.DrawImage(hud, top, top, SKSamplingOptions.Default);
        surface.Canvas.DrawImage(hud, bottom, SKRect.Create(0, video.Height - frame.BandHeight, video.Width, frame.BandHeight), SKSamplingOptions.Default);

        using var picture = surface.Snapshot();
        using var encoded = picture.Encode(SKEncodedImageFormat.Png, 100);
        using var file = File.Create(path);

        encoded.SaveTo(file);
    }
}
