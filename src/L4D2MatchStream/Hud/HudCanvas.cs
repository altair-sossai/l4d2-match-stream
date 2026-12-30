using System.Text;
using SkiaSharp;

namespace L4D2MatchStream.Hud;

public class HudCanvas(SKCanvas canvas, HudAssets assets)
{
    // Half of the height of a capital letter, as a part of the size of the font: what centres a text on a line.
    private const float HalfCapital = 0.35f;

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public void Gradient(SKRect area, SKPoint from, SKPoint to, SKColor first, SKColor last)
    {
        using var shader = SKShader.CreateLinearGradient(from, to, [first, last], SKShaderTileMode.Clamp);
        using var paint = new SKPaint();

        paint.Shader = shader;

        canvas.DrawRect(area, paint);
    }

    public void Rectangle(SKRect area, SKColor color)
    {
        using var paint = Fill(color);

        canvas.DrawRect(area, paint);
    }

    public void Shape(string outline, SKColor color)
    {
        using var path = SKPath.ParseSvgPathData(outline);
        using var paint = Fill(color);

        canvas.DrawPath(path, paint);
    }

    public void Shape(string outline, SKColor left, SKColor right)
    {
        using var path = SKPath.ParseSvgPathData(outline);
        using var shader = SKShader.CreateLinearGradient(new SKPoint(path.Bounds.Left, 0), new SKPoint(path.Bounds.Right, 0), [left, right], SKShaderTileMode.Clamp);
        using var paint = Fill(left);

        paint.Shader = shader;

        canvas.DrawPath(path, paint);
    }

    // What is drawn until the next restore grows from the top of the given side of the video.
    public void Zoom(float zoom, float side)
    {
        canvas.Save();
        canvas.Scale(zoom, zoom, side, 0);
    }

    public void ClipTo(SKRect area)
    {
        canvas.Save();
        canvas.ClipRect(area);
    }

    public void Restore()
    {
        canvas.Restore();
    }

    public void Face(string format, string name, SKRect area, SKPoint focus, SKColorFilter? filter)
    {
        var image = assets.Image(format, name) ?? assets.Image(AppConsts.HudInfectedAsset, AppConsts.HudUnknownFace);

        if (image is null)
            return;

        var scale = Math.Max(area.Width / image.Width, area.Height / image.Height);
        var width = area.Width / scale;
        var height = area.Height / scale;
        var part = SKRect.Create((image.Width - width) * focus.X, (image.Height - height) * focus.Y, width, height);

        using var paint = new SKPaint();

        paint.IsAntialias = true;
        paint.ColorFilter = filter;

        canvas.DrawImage(image, part, area, Sampling, paint);
    }

    // The icons are white and take the colour of where they are drawn.
    public float Icon(string name, float left, float middle, SKSize limit, SKColor color)
    {
        var image = assets.Image(AppConsts.HudItemAsset, name);

        if (image is null)
            return 0;

        var width = IconWidth(image, limit);
        var height = image.Height * width / image.Width;

        using var filter = SKColorFilter.CreateBlendMode(color, SKBlendMode.SrcIn);
        using var paint = new SKPaint();

        paint.ColorFilter = filter;

        canvas.DrawImage(image, SKRect.Create(left, middle - height / 2, width, height), Sampling, paint);

        return width;
    }

    public float IconFromTheRight(string name, float right, float middle, SKSize limit, SKColor color)
    {
        var image = assets.Image(AppConsts.HudItemAsset, name);

        return image is null ? 0 : Icon(name, right - IconWidth(image, limit), middle, limit, color);
    }

    public float Width(params HudText[] texts)
    {
        return texts.Sum(text => Runs(text).Sum(run => run.Width));
    }

    public void Text(float left, float middle, params HudText[] texts)
    {
        // Texts of different sizes on the same line stand on the same base, the one of the smallest.
        var baseline = middle + texts.Min(text => text.Size) * HalfCapital;
        var position = left;

        foreach (var text in texts)
        {
            using var paint = Fill(text.Color);
            using var shadow = text.Shadow.Alpha > 0 ? SKImageFilter.CreateDropShadow(0, 1, 1, 1, text.Shadow) : null;

            paint.ImageFilter = shadow;

            foreach (var run in Runs(text))
            {
                using var font = Font(run.Typeface, text.Size);

                canvas.DrawText(run.Text, position, baseline, SKTextAlign.Left, font, paint);

                position += run.Width;
            }
        }
    }

    public void TextFromTheRight(float right, float middle, params HudText[] texts)
    {
        Text(right - Width(texts), middle, texts);
    }

    public void TextInTheMiddle(float center, float middle, params HudText[] texts)
    {
        Text(center - Width(texts) / 2, middle, texts);
    }

    private List<HudRun> Runs(HudText text)
    {
        var runs = Split(text.Text, text.Size);

        if (runs.Sum(run => run.Width) <= text.MaxWidth)
            return runs;

        var runes = text.Text.EnumerateRunes().ToList();

        while (runes.Count > 0)
        {
            runes.RemoveAt(runes.Count - 1);

            var shorter = string.Concat(runes).TrimEnd() + AppConsts.HudEllipsis;

            runs = Split(shorter, text.Size);

            if (runs.Sum(run => run.Width) <= text.MaxWidth)
                break;
        }

        return runs;
    }

    private List<HudRun> Split(string text, float size)
    {
        var runs = new List<HudRun>();
        var pending = new StringBuilder();

        SKTypeface? current = null;

        foreach (var rune in text.EnumerateRunes())
        {
            var next = Rune.IsControl(rune) ? null : assets.TypefaceWith(rune.Value);

            // A character that no font of the machine has would be an empty box.
            if (next is null)
                continue;

            if (current is not null && current != next)
            {
                runs.Add(new HudRun(pending.ToString(), current, size));
                pending.Clear();
            }

            current = next;
            pending.Append(rune);
        }

        if (current is not null)
            runs.Add(new HudRun(pending.ToString(), current, size));

        return runs;
    }

    private static float IconWidth(SKImage image, SKSize limit)
    {
        return image.Width * Math.Min(limit.Width / image.Width, limit.Height / image.Height);
    }

    private static SKPaint Fill(SKColor color)
    {
        return new SKPaint
        {
            Color = color,
            IsAntialias = true
        };
    }

    public static SKFont Font(SKTypeface typeface, float size)
    {
        return new SKFont(typeface, size)
        {
            Edging = SKFontEdging.Antialias,
            Subpixel = true
        };
    }
}
