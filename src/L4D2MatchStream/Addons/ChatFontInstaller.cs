using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Addons;

public class ChatFontInstaller(AddonSettings settings, ILogger<ChatFontInstaller> logger)
{
    public bool Install()
    {
        if (settings.Directory.Length == 0)
            return true;

        // The folder only exists after the game was installed, at the first sign-in to Steam.
        if (!Directory.Exists(settings.Directory))
            return false;

        var path = Path.Combine(settings.Directory, AppConsts.ChatFontAddon);

        if (settings.ChatFontPercent == AppConsts.ChatFontGamePercent)
        {
            if (!File.Exists(path))
                return true;

            File.Delete(path);

            logger.LogInformation("The chat has the font of the game again: the addon of the chat font was removed.");

            return true;
        }

        if (settings.ChatFontPercent < AppConsts.ChatFontMinPercent || settings.ChatFontPercent > AppConsts.ChatFontMaxPercent)
        {
            logger.LogWarning("Stream:Addons:ChatFontPercent goes from {Minimum} to {Maximum}: the font of the chat was left as it is.", AppConsts.ChatFontMinPercent, AppConsts.ChatFontMaxPercent);

            return false;
        }

        try
        {
            // The addon is made from the file of the installed game, so no file of the game is kept with this program and an update of the game is followed.
            var package = Path.Combine(settings.Directory, AppConsts.GamePackage);
            var scheme = Read(package);
            var enlarged = scheme is null ? null : Enlarge(scheme);

            if (enlarged is null)
            {
                logger.LogWarning("The addon of the chat font was not built: the game has no chat font to enlarge.");

                return false;
            }

            var addon = Pack(enlarged);
            var current = File.Exists(path) ? File.ReadAllBytes(path) : [];

            if (current.SequenceEqual(addon))
                return true;

            // The game only finds whole files: the addon is written under another name and takes its place when it is complete.
            var partial = path + AppConsts.PartialExtension;

            File.WriteAllBytes(partial, addon);
            File.Move(partial, path, true);

            logger.LogInformation("The addon of the chat font was built: the font of the chat is at {Percent}% of the size the game gives it.", settings.ChatFontPercent);

            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            logger.LogWarning("The addon of the chat font could not be built: {Message}", exception.Message);

            return false;
        }
    }

    private static byte[]? Read(string package)
    {
        using var stream = File.OpenRead(package);
        using var reader = new BinaryReader(stream, Encoding.Latin1);

        var signature = reader.ReadUInt32();
        var version = reader.ReadUInt32();
        var listLength = reader.ReadUInt32();

        if (signature != AppConsts.PackageSignature || version != AppConsts.PackageFirstVersion)
            throw new InvalidDataException("The package of the game is not in the format this program reads.");

        var extension = string.Empty;
        var folder = string.Empty;
        var level = 0;

        // The list has three levels, each one closed by an empty name: the extensions, the folders of an extension and the files of a folder.
        while (level >= 0)
        {
            var name = ReadName(reader);

            if (name.Length == 0)
            {
                level--;

                continue;
            }

            if (level == 0)
            {
                extension = name;
                level++;

                continue;
            }

            if (level == 1)
            {
                folder = name;
                level++;

                continue;
            }

            // The checksum of the file comes first and is not looked at.
            reader.ReadUInt32();

            var preloadLength = reader.ReadUInt16();
            var archive = reader.ReadUInt16();
            var offset = reader.ReadUInt32();
            var length = reader.ReadInt32();
            var entryEnd = reader.ReadUInt16();
            var preload = reader.ReadBytes(preloadLength);

            if (entryEnd != AppConsts.PackageEntryEnd)
                throw new InvalidDataException("The list of files of the package of the game could not be read.");

            var isTheChatScheme = extension.Equals(AppConsts.ChatSchemeExtension, StringComparison.OrdinalIgnoreCase)
                && folder.Equals(AppConsts.ChatSchemeFolder, StringComparison.OrdinalIgnoreCase)
                && name.Equals(AppConsts.ChatSchemeName, StringComparison.OrdinalIgnoreCase);

            if (!isTheChatScheme)
                continue;

            // The scheme is a short text: a size that says otherwise comes from a list that was read wrong, and no room is set aside for it.
            if (length < 0 || length > AppConsts.ChatSchemeMaxBytes)
                throw new InvalidDataException("The chat scheme of the package of the game does not have the size of a scheme.");

            var content = new byte[length];

            if (archive == AppConsts.PackageOwnArchive)
            {
                stream.Position = AppConsts.PackageHeaderLength + listLength + offset;
                stream.ReadExactly(content);
            }
            else
            {
                // The content of most files is in numbered files beside the one with the list.
                var archiveSuffix = string.Format(CultureInfo.InvariantCulture, AppConsts.PackageArchiveSuffix, archive);
                var archivePath = package[..^AppConsts.PackageDirectorySuffix.Length] + archiveSuffix;

                using var data = File.OpenRead(archivePath);

                data.Position = offset;
                data.ReadExactly(content);
            }

            return [.. preload, .. content];
        }

        return null;
    }

    private static string ReadName(BinaryReader reader)
    {
        var name = new StringBuilder();

        for (var character = reader.ReadByte(); character != 0; character = reader.ReadByte())
            name.Append((char)character);

        return name.ToString();
    }

    private byte[]? Enlarge(byte[] scheme)
    {
        var text = Encoding.Latin1.GetString(scheme);
        var key = text.IndexOf(AppConsts.ChatFontKey, StringComparison.Ordinal);
        var start = key < 0 ? -1 : text.IndexOf(AppConsts.BlockStart, key);

        if (start < 0)
            return null;

        var end = start;
        var depth = 0;

        // The font has one block for each range of screen heights, inside its own.
        do
        {
            if (text[end] == AppConsts.BlockStart)
                depth++;

            if (text[end] == AppConsts.BlockEnd)
                depth--;

            end++;
        }
        while (depth > 0 && end < text.Length);

        var sizes = new Regex(AppConsts.FontTallPattern);
        var enlarged = new StringBuilder();
        var copied = 0;

        for (var match = sizes.Match(text, start, end - start); match.Success; match = match.NextMatch())
        {
            var tall = match.Groups[AppConsts.FontTallGroup];
            var size = int.Parse(tall.Value, CultureInfo.InvariantCulture);
            var scaled = (int)Math.Round(size * settings.ChatFontPercent / (double)AppConsts.ChatFontGamePercent, MidpointRounding.AwayFromZero);

            enlarged.Append(text, copied, tall.Index - copied);
            enlarged.Append(scaled.ToString(CultureInfo.InvariantCulture));

            copied = tall.Index + tall.Length;
        }

        if (copied == 0)
            return null;

        enlarged.Append(text, copied, text.Length - copied);

        var result = enlarged.ToString();

        return Encoding.Latin1.GetBytes(result);
    }

    private static byte[] Pack(byte[] scheme)
    {
        var information = Encoding.Latin1.GetBytes(AppConsts.ChatFontAddonInformation);

        using var list = new MemoryStream();
        using var listWriter = new BinaryWriter(list, Encoding.Latin1);

        WriteEntry(listWriter, AppConsts.AddonInformationExtension, AppConsts.PackageRootFolder, AppConsts.AddonInformationName, information, 0);
        WriteEntry(listWriter, AppConsts.ChatSchemeExtension, AppConsts.ChatSchemeFolder, AppConsts.ChatSchemeName, scheme, information.Length);

        // The empty name that closes the list of extensions.
        listWriter.Write(byte.MinValue);
        listWriter.Flush();

        using var addon = new MemoryStream();
        using var writer = new BinaryWriter(addon, Encoding.Latin1);

        writer.Write(AppConsts.PackageSignature);
        writer.Write(AppConsts.PackageFirstVersion);
        writer.Write((uint)list.Length);
        writer.Write(list.ToArray());
        writer.Write(information);
        writer.Write(scheme);
        writer.Flush();

        return addon.ToArray();
    }

    private static void WriteEntry(BinaryWriter writer, string extension, string folder, string name, byte[] content, int offset)
    {
        var names = string.Format(CultureInfo.InvariantCulture, AppConsts.PackageEntryNames, extension, folder, name);

        writer.Write(names.ToCharArray());
        writer.Write(Checksum(content));
        writer.Write(ushort.MinValue);
        writer.Write(AppConsts.PackageOwnArchive);
        writer.Write((uint)offset);
        writer.Write((uint)content.Length);
        writer.Write(AppConsts.PackageEntryEnd);

        // Two empty names: the folder has no other file and the extension no other folder.
        writer.Write(ushort.MinValue);
    }

    private static uint Checksum(byte[] content)
    {
        var checksum = uint.MaxValue;

        foreach (var value in content)
        {
            checksum ^= value;

            for (var bit = 0; bit < AppConsts.BitsOfAByte; bit++)
                checksum = (checksum & 1) == 0 ? checksum >> 1 : (checksum >> 1) ^ AppConsts.ChecksumPolynomial;
        }

        return ~checksum;
    }
}
