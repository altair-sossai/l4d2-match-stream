using SkiaSharp;

namespace L4D2MatchStream.Hud;

public static class HudFilters
{
    public static SKColorFilter Gray(float brightness)
    {
        var red = 0.2126f * brightness;
        var green = 0.7152f * brightness;
        var blue = 0.0722f * brightness;

        return SKColorFilter.CreateColorMatrix(
        [
            red, green, blue, 0, 0,
            red, green, blue, 0, 0,
            red, green, blue, 0, 0,
            0, 0, 0, 1, 0
        ]);
    }
}
