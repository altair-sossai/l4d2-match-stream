using System.Globalization;
using L4D2MatchStream.Hud;
using SkiaSharp;

namespace L4D2MatchStream.Tests.Hud;

[TestClass]
public class HudHealthBarTests
{
    private static readonly SKRect Area = new(0, 0, 200, 20);

    [TestMethod]
    [DataRow(40, 0, 0x22, 0xB1, 0x4C)]
    [DataRow(39, 0, 0xFF, 0xB9, 0x38)]
    [DataRow(30, 50, 0xFF, 0xB9, 0x38)]
    [DataRow(25, 75, 0xFF, 0xB9, 0x38)]
    [DataRow(24, 50, 0xE0, 0x46, 0x3A)]
    public void Takes_the_color_from_the_health_that_does_not_fade(int health, int buffer, int red, int green, int blue)
    {
        var line = HudScene.Survivors[0].Replace("health=92|buffer=0", string.Create(CultureInfo.InvariantCulture, $"health={health}|buffer={buffer}"));
        var state = HudScene.Read(HudScene.LiveMatch, line);

        Assert.IsNotNull(state);

        using var image = new SKBitmap(200, 20);
        using var canvas = new SKCanvas(image);

        var bar = new HudHealthBar(new HudCanvas(canvas, new HudAssets()), Area, 12);

        bar.Draw(state.Survivors[0]);

        Assert.AreEqual(new SKColor((byte)red, (byte)green, (byte)blue), image.GetPixel(10, 5));
    }
}
