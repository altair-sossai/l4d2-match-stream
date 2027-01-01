using System.Text;
using L4D2MatchStream.Addons;
using L4D2MatchStream.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Addons;

[TestClass]
public class ChatFontInstallerTests
{
    private const string Addon = "stream_chat_font.vpk";
    private const int Bigger = 160;
    private const int Twice = 200;
    private const int PreloadLength = 6;

    private static readonly byte[] Other = "another file"u8.ToArray();
    private static readonly DateTime LongAgo = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private readonly string game = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    private string Addons => Path.Combine(game, "addons");

    [TestInitialize]
    public void CreateTheFolderOfTheAddons()
    {
        Directory.CreateDirectory(Addons);
    }

    [TestCleanup]
    public void RemoveTheFolderOfTheGame()
    {
        if (Directory.Exists(game))
            Directory.Delete(game, true);
    }

    [TestMethod]
    public void TheChatFontIsEnlargedAndTheRestOfTheSchemeStays()
    {
        WritePackage(Scheme("14", "20", "22"));

        var installed = Installer(Bigger).Install();
        var addon = File.ReadAllBytes(Path.Combine(Addons, Addon));
        var text = Encoding.Latin1.GetString(addon);

        Assert.IsTrue(installed);
        Assert.Contains(Scheme("22", "32", "35"), text);
        Assert.Contains("addoninfo", text);
        Assert.IsFalse(File.Exists(Path.Combine(Addons, Addon + ".part")));
    }

    [TestMethod]
    public void TheAddonBuiltIsAPackageThisProgramReads()
    {
        WritePackage(Scheme("14", "20", "22"));

        Installer(Bigger).Install();

        // The addon takes the place of the package of the game: what was written is read back with the same rules.
        File.Move(Path.Combine(Addons, Addon), Path.Combine(game, "pak01_dir.vpk"), true);

        var installed = Installer(Twice).Install();
        var addon = File.ReadAllBytes(Path.Combine(Addons, Addon));
        var text = Encoding.Latin1.GetString(addon);

        Assert.IsTrue(installed);
        Assert.Contains(Scheme("44", "64", "70"), text);
    }

    [TestMethod]
    public void TheAddonAlreadyBuiltIsNotWrittenAgain()
    {
        WritePackage(Scheme("14", "20", "22"));

        Installer(Bigger).Install();

        var path = Path.Combine(Addons, Addon);

        File.SetLastWriteTimeUtc(path, LongAgo);

        var installed = Installer(Bigger).Install();

        Assert.IsTrue(installed);
        Assert.AreEqual(LongAgo, File.GetLastWriteTimeUtc(path));
    }

    [TestMethod]
    public void AnotherPercentBuildsTheAddonAgain()
    {
        WritePackage(Scheme("14", "20", "22"));

        Installer(Bigger).Install();

        var installed = Installer(Twice).Install();
        var addon = File.ReadAllBytes(Path.Combine(Addons, Addon));
        var text = Encoding.Latin1.GetString(addon);

        Assert.IsTrue(installed);
        Assert.Contains(Scheme("28", "40", "44"), text);
    }

    [TestMethod]
    public void TheSizeOfTheGameRemovesTheAddon()
    {
        WritePackage(Scheme("14", "20", "22"));

        Installer(Bigger).Install();

        var removed = Installer(100).Install();
        var again = Installer(100).Install();

        Assert.IsTrue(removed);
        Assert.IsTrue(again);
        Assert.IsFalse(File.Exists(Path.Combine(Addons, Addon)));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(49)]
    [DataRow(301)]
    public void APercentOutOfTheRangeBuildsNothing(int percent)
    {
        WritePackage(Scheme("14", "20", "22"));

        var installed = Installer(percent).Install();

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    [TestMethod]
    public void APackageWithoutTheChatSchemeBuildsNothing()
    {
        WritePackage(null);

        var installed = Installer(Bigger).Install();

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    [TestMethod]
    public void ASchemeWithoutTheChatFontBuildsNothing()
    {
        WritePackage("""
            Scheme
            {
            	Fonts
            	{
            		"HL2ChatFont"
            		{
            			"1"
            			{
            				"tall"		"17"
            			}
            		}
            	}
            }
            """);

        var installed = Installer(Bigger).Install();

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    [TestMethod]
    public void AFileThatIsNotAPackageBuildsNothing()
    {
        File.WriteAllBytes(Path.Combine(game, "pak01_dir.vpk"), Other);

        var installed = Installer(Bigger).Install();

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(AppConsts.ChatSchemeMaxBytes + 1)]
    [DataRow(int.MaxValue)]
    public void ASchemeWithASizeNoSchemeHasBuildsNothing(int length)
    {
        WritePackage(Scheme("14", "20", "22"), length);

        var installed = Installer(Bigger).Install();

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    [TestMethod]
    public void AGameWithoutItsPackageIsTriedAgainLater()
    {
        var installed = Installer(Bigger).Install();

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    [TestMethod]
    public void AGameThatIsNotInstalledYetIsTriedAgainLater()
    {
        Directory.Delete(Addons);

        var installed = Installer(Bigger).Install();

        Assert.IsFalse(installed);
        Assert.IsFalse(Directory.Exists(Addons));
    }

    [TestMethod]
    public void WithoutAFolderOfAddonsNothingIsBuilt()
    {
        WritePackage(Scheme("14", "20", "22"));

        var settings = new AddonSettings
        {
            ChatFontPercent = Bigger
        };

        var installer = new ChatFontInstaller(settings, NullLogger<ChatFontInstaller>.Instance);
        var installed = installer.Install();

        Assert.IsTrue(installed);
        Assert.IsEmpty(Directory.GetFiles(Addons));
    }

    private static string Scheme(string small, string windows, string linux)
    {
        return $$"""
            Scheme
            {
            	BaseSettings
            	{
            		"tall"		"3"
            	}
            	Fonts
            	{
            		"Default"
            		{
            			"1"
            			{
            				"name"		"Trade Gothic"
            				"tall"		"22"
            			}
            		}
            		"HL2ChatFont"
            		{
            			"1"
            			{
            				"tall"		"17"
            			}
            		}
            		"ChatFont"
            		{
            			"1"
            			{
            				"name"		"Tahoma"
            				"tall"		"{{small}}"
            				"yres"	"600 767"
            			}
            			"2"
            			{
            				"tall"		"{{windows}}" [!$LINUX]
            				"tall"		"{{linux}}" [$LINUX]
            				"yres"	"1024 1199"
            			}
            		}
            	}
            	Borders
            	{
            		"tall"		"9"
            	}
            }
            """;
    }

    private void WritePackage(string? scheme)
    {
        var length = scheme is null ? 0 : scheme.Length - PreloadLength;

        WritePackage(scheme, length);
    }

    // The package of the game as the game ships it: the list in one file, with the first bytes of the scheme, and the rest of the content in a numbered file beside it. The length is what the list says the rest of the scheme takes.
    private void WritePackage(string? scheme, int length)
    {
        using var list = new MemoryStream();
        using var writer = new BinaryWriter(list, Encoding.Latin1);

        WriteName(writer, "txt");
        WriteName(writer, "scripts");
        WriteEntry(writer, "other", [], 0, Other.Length);
        WriteName(writer, string.Empty);
        WriteName(writer, string.Empty);

        WriteName(writer, "res");
        WriteName(writer, "resource/ui");
        WriteEntry(writer, "chatscheme", [], 0, Other.Length);
        WriteName(writer, string.Empty);

        var content = scheme is null ? [] : Encoding.Latin1.GetBytes(scheme);

        if (scheme is not null)
        {
            WriteName(writer, "RESOURCE");
            WriteEntry(writer, "other", [], 0, Other.Length);
            WriteEntry(writer, "ChatScheme", content[..PreloadLength], Other.Length, length);
            WriteName(writer, string.Empty);
        }

        WriteName(writer, string.Empty);
        WriteName(writer, string.Empty);
        writer.Flush();

        using var directory = File.Create(Path.Combine(game, "pak01_dir.vpk"));
        using var header = new BinaryWriter(directory);

        header.Write(0x55AA1234);
        header.Write(1);
        header.Write((int)list.Length);
        header.Write(list.ToArray());

        using var archive = File.Create(Path.Combine(game, "pak01_000.vpk"));

        archive.Write(Other);

        if (scheme is not null)
            archive.Write(content, PreloadLength, content.Length - PreloadLength);
    }

    private static void WriteName(BinaryWriter writer, string name)
    {
        writer.Write(name.ToCharArray());
        writer.Write(byte.MinValue);
    }

    private static void WriteEntry(BinaryWriter writer, string name, byte[] preload, int offset, int length)
    {
        WriteName(writer, name);

        writer.Write(0);
        writer.Write((ushort)preload.Length);
        writer.Write(ushort.MinValue);
        writer.Write(offset);
        writer.Write(length);
        writer.Write(ushort.MaxValue);
        writer.Write(preload);
    }

    private ChatFontInstaller Installer(int percent)
    {
        var settings = new AddonSettings
        {
            Directory = Addons,
            ChatFontPercent = percent
        };

        return new ChatFontInstaller(settings, NullLogger<ChatFontInstaller>.Instance);
    }
}
