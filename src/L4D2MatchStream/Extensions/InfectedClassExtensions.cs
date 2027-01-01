using L4D2MatchStream.Hud.Enums;

namespace L4D2MatchStream.Extensions;

public static class InfectedClassExtensions
{
    // The picture of each class has the name of the class, in small letters.
    public static string ToAssetName(this InfectedClass infectedClass)
    {
        var name = infectedClass.ToString();

        return name.ToLowerInvariant();
    }
}
