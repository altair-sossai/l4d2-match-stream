using System.Globalization;
using System.Reflection;
using L4D2MatchStream.Hud.Enums;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudAssets
{
    private static readonly Dictionary<HudTypeface, string> TypefaceNames = new()
    {
        [HudTypeface.Medium] = "BarlowSemiCondensed-Medium",
        [HudTypeface.SemiBold] = "BarlowSemiCondensed-SemiBold",
        [HudTypeface.Bold] = "BarlowSemiCondensed-Bold",
        [HudTypeface.Condensed] = "BarlowCondensed-Bold"
    };

    private readonly Dictionary<HudTypeface, SKTypeface> typefaces = [];
    private readonly Dictionary<string, SKImage?> images = [];
    private readonly Dictionary<int, SKTypeface?> fallbacks = [];

    public SKTypeface Typeface(HudTypeface typeface)
    {
        if (typefaces.TryGetValue(typeface, out var loaded))
            return loaded;

        var asset = string.Format(CultureInfo.InvariantCulture, AppConsts.HudFontAsset, TypefaceNames[typeface]);

        using var data = Read(asset) ?? throw new FileNotFoundException(asset);

        return typefaces[typeface] = SKTypeface.FromData(data);
    }

    public SKTypeface? TypefaceWith(HudTypeface typeface, int character)
    {
        var preferred = Typeface(typeface);

        using var font = new SKFont(preferred);

        if (font.ContainsGlyph(character))
            return preferred;

        if (!fallbacks.TryGetValue(character, out var fallback))
            fallbacks[character] = fallback = SKFontManager.Default.MatchCharacter(null, SKFontStyle.Bold, null, character);

        return fallback;
    }

    public SKImage? Image(string format, string name)
    {
        var asset = string.Format(CultureInfo.InvariantCulture, format, name);

        if (images.TryGetValue(asset, out var loaded))
            return loaded;

        using var data = Read(asset);

        return images[asset] = data is null ? null : SKImage.FromEncodedData(data);
    }

    private static SKData? Read(string asset)
    {
        var name = string.Format(CultureInfo.InvariantCulture, AppConsts.HudAssetFormat, asset);

        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);

        return stream is null ? null : SKData.Create(stream);
    }
}
