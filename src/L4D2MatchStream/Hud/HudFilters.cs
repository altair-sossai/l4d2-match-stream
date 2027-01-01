using SkiaSharp;

namespace L4D2MatchStream.Hud;

public static class HudFilters
{
    public static SKColorFilter Dead()
    {
        return Gray(0.45f);
    }

    public static SKColorFilter LastLife()
    {
        return Gray(1.1f);
    }

    // A boss that the survivors have left behind.
    public static SKColorFilter Past()
    {
        return Gray(0.65f);
    }

    // The pictures of the infected have a red background, almost black in a common gray: with more of the red it is light, and who is in front of it can be told.
    public static SKColorFilter Ghost()
    {
        return Gray(0.84f, 0.42f, 0.14f);
    }

    private static SKColorFilter Gray(float brightness)
    {
        return Gray(0.2126f * brightness, 0.7152f * brightness, 0.0722f * brightness);
    }

    private static SKColorFilter Gray(float red, float green, float blue)
    {
        return SKColorFilter.CreateColorMatrix(
        [
            red, green, blue, 0, 0,
            red, green, blue, 0, 0,
            red, green, blue, 0, 0,
            0, 0, 0, 1, 0
        ]);
    }
}
