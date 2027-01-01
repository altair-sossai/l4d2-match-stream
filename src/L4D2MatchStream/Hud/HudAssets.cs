using System.Globalization;
using System.Reflection;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudAssets
{
    private const float Weight = 500;

    private static readonly SKFourByteTag WeightAxis = SKFourByteTag.Parse("wght");

    private readonly SKTypeface typeface = Load();
    private readonly Dictionary<string, SKImage?> images = [];
    private readonly Dictionary<int, SKTypeface?> typefaces = [];

    // Asked for every character of every text, up to ten times a second: the answer for a character never changes.
    public SKTypeface? TypefaceWith(int character)
    {
        if (typefaces.TryGetValue(character, out var chosen))
            return chosen;

        using var font = new SKFont(typeface);

        return typefaces[character] = font.ContainsGlyph(character) ? typeface : SKFontManager.Default.MatchCharacter(null, SKFontStyle.Normal, null, character);
    }

    public SKImage? Image(string format, string name)
    {
        var asset = string.Format(CultureInfo.InvariantCulture, format, name);

        if (images.TryGetValue(asset, out var loaded))
            return loaded;

        using var data = Read(asset);

        return images[asset] = data is null ? null : SKImage.FromEncodedData(data);
    }

    private static SKTypeface Load()
    {
        using var data = Read(AppConsts.HudFontAsset) ?? throw new FileNotFoundException(AppConsts.HudFontAsset);
        using var font = SKTypeface.FromData(data);

        SKFontVariationPositionCoordinate[] position =
        [
            new()
            {
                Axis = WeightAxis,
                Value = Weight
            }
        ];

        return font.Clone(position);
    }

    private static SKData? Read(string asset)
    {
        var name = string.Format(CultureInfo.InvariantCulture, AppConsts.HudAssetFormat, asset);
        var assembly = Assembly.GetExecutingAssembly();

        using var stream = assembly.GetManifestResourceStream(name);

        return stream is null ? null : SKData.Create(stream);
    }
}
