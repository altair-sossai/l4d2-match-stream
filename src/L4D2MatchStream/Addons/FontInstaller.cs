using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Addons;

public class FontInstaller(HttpClient http, AddonSettings settings, ILogger<FontInstaller> logger)
{
    public async Task<bool> InstallAsync(CancellationToken cancellationToken)
    {
        if (settings.Fonts.Length == 0 || settings.FontsDirectory.Length == 0)
            return true;

        Directory.CreateDirectory(settings.FontsDirectory);

        var installed = true;

        foreach (var address in settings.Fonts)
            installed &= await InstallAsync(address, cancellationToken);

        return installed;
    }

    private async Task<bool> InstallAsync(string address, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var source) || source.Scheme != Uri.UriSchemeHttps)
        {
            logger.LogWarning("A font of Stream:Addons:Fonts is not an https address and was left out.");

            return false;
        }

        // An address is downloaded once: the mark left beside the fonts says it was already installed.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(address));
        var name = Convert.ToHexString(hash)[..AppConsts.FontMarkerLength];
        var marker = Path.Combine(settings.FontsDirectory, AppConsts.FontMarkerPrefix + name + AppConsts.FontMarkerExtension);

        if (File.Exists(marker))
            return true;

        try
        {
            var content = await http.GetByteArrayAsync(source, cancellationToken);
            var isAnArchive = content.Take(AppConsts.ZipSignature.Length).SequenceEqual(AppConsts.ZipSignature);
            var fonts = isAnArchive ? Extract(content) : Save(source, content);

            if (fonts == 0)
            {
                logger.LogWarning("The address {Address} has no font file (.ttf or .otf).", address);

                return false;
            }

            await File.WriteAllTextAsync(marker, address, cancellationToken);

            logger.LogInformation("{Fonts} font files of {Address} were installed.", fonts, address);

            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidDataException || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("The fonts of {Address} could not be installed: {Message}", address, exception.Message);

            return false;
        }
    }

    private int Extract(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        // The name of an entry has no folder, so a file of the archive never lands outside the folder of the fonts.
        var fonts = archive.Entries
            .Where(entry => IsAFont(entry.Name))
            .ToList();

        var room = AppConsts.FontArchiveMaxBytes;

        foreach (var font in fonts)
        {
            // An archive can open into far more than it weighs: a font is written only while what the fonts say they take fits.
            room -= font.Length;

            if (room < 0)
                throw new InvalidDataException("The fonts of the archive take more room than this program gives them.");

            font.ExtractToFile(Path.Combine(settings.FontsDirectory, font.Name), true);
        }

        return fonts.Count;
    }

    private int Save(Uri source, byte[] content)
    {
        var name = Path.GetFileName(source.LocalPath);

        if (!IsAFont(name))
            return 0;

        File.WriteAllBytes(Path.Combine(settings.FontsDirectory, name), content);

        return 1;
    }

    private static bool IsAFont(string name)
    {
        return AppConsts.FontExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase);
    }
}
