using System.Reflection;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Tests.Hud;

[TestClass]
public class HudPainterTests
{
    // The program builds the painter when it starts, also with the HUD off, where a failure stops it: the fonts wait for the first drawing, which a broadcast survives.
    [TestMethod]
    public void Loads_the_fonts_only_for_the_first_drawing()
    {
        var settings = new HudSettings();
        var video = new VideoFormat();
        var painter = new HudPainter(settings);
        var frame = new HudFrame(video);

        var fields = typeof(HudPainter).GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
        var assets = fields.Single(field => field.FieldType == typeof(HudAssets));

        Assert.IsNull(assets.GetValue(painter));

        painter.Paint(null, frame);

        Assert.IsNotNull(assets.GetValue(painter));
    }
}
