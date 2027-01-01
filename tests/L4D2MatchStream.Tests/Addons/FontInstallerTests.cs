using System.IO.Compression;
using System.Net;
using L4D2MatchStream.Addons;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Addons;

[TestClass]
public class FontInstallerTests
{
    private const string Archive = "https://fonts.example.com/dl/?f=a_font";
    private const string Font = "https://fonts.example.com/files/Wide.otf";
    private const int ZerosLength = 1024 * 1024;

    private static readonly byte[] Content = [1, 2, 3, 4, 5];

    private readonly FakeHttpHandler handler = new();
    private readonly string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    [TestCleanup]
    public void RemoveTheFolderOfTheFonts()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, true);
    }

    [TestMethod]
    public async Task TheFontsOfAnArchiveAreInstalledWithoutItsOtherFilesNorItsFolders()
    {
        handler.Answer(HttpStatusCode.OK, Zip("NARROW.TTF", "folder/Wide.otf", "readme.txt", "../outside.ttf"));

        var installed = await Installer(Archive).InstallAsync(CancellationToken.None);

        // On Linux a search pattern tells upper case from lower case and would leave NARROW.TTF out.
        var fonts = Directory.GetFiles(directory)
            .Select(Path.GetFileName)
            .Where(name => name!.EndsWith("tf", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Assert.IsTrue(installed);
        CollectionAssert.AreEqual(new[] { "NARROW.TTF", "outside.ttf", "Wide.otf" }, fonts);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(Path.Combine(directory, "NARROW.TTF")));
        Assert.IsFalse(File.Exists(Path.Combine(directory, "readme.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(Path.GetDirectoryName(directory)!, "outside.ttf")));
    }

    [TestMethod]
    public async Task AnAddressOfAFontFileIsSavedWithItsName()
    {
        handler.Answer(HttpStatusCode.OK, Content);

        var installed = await Installer(Font).InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(Path.Combine(directory, "Wide.otf")));
    }

    [TestMethod]
    public async Task AnAddressAlreadyInstalledIsNotDownloadedAgain()
    {
        handler.Answer(HttpStatusCode.OK, Zip("NARROW.TTF"));

        await Installer(Archive).InstallAsync(CancellationToken.None);

        var installed = await Installer(Archive).InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        Assert.HasCount(1, handler.Requests);
    }

    [TestMethod]
    public async Task AnAddressThatFailsIsTriedAgain()
    {
        handler.Answer(HttpStatusCode.NotFound, Content);
        handler.Answer(HttpStatusCode.OK, Zip("NARROW.TTF"));

        var failed = await Installer(Archive).InstallAsync(CancellationToken.None);
        var installed = await Installer(Archive).InstallAsync(CancellationToken.None);

        Assert.IsFalse(failed);
        Assert.IsTrue(installed);
        Assert.IsTrue(File.Exists(Path.Combine(directory, "NARROW.TTF")));
    }

    [TestMethod]
    [DataRow("http://fonts.example.com/files/Wide.otf")]
    [DataRow("fonts/Wide.otf")]
    public async Task AnAddressThatIsNotHttpsIsNeverAsked(string address)
    {
        var installed = await Installer(address).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.IsEmpty(handler.Requests);
    }

    [TestMethod]
    public async Task AnAddressWithoutAFontIsNotInstalled()
    {
        handler.Answer(HttpStatusCode.OK, Zip("readme.txt"));
        handler.Answer(HttpStatusCode.OK, Content);

        var archive = await Installer(Archive).InstallAsync(CancellationToken.None);
        var page = await Installer("https://fonts.example.com/page.html").InstallAsync(CancellationToken.None);

        Assert.IsFalse(archive);
        Assert.IsFalse(page);
        Assert.IsEmpty(Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task AnArchiveWhoseFontsTakeMoreRoomThanTheyAreGivenIsNotInstalled()
    {
        handler.Answer(HttpStatusCode.OK, Zip("Huge.ttf", AppConsts.FontArchiveMaxBytes + 1));

        var installed = await Installer(Archive).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.IsEmpty(Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task WithoutFontsNothingIsAskedNorCreated()
    {
        var installed = await Installer().InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        Assert.IsEmpty(handler.Requests);
        Assert.IsFalse(Directory.Exists(directory));
    }

    // An archive with one file of zeros: it weighs little and opens into the length asked.
    private static byte[] Zip(string name, long length)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            var entry = archive.CreateEntry(name, CompressionLevel.Fastest);
            var zeros = new byte[ZerosLength];

            using var target = entry.Open();

            for (var written = 0L; written < length; written += zeros.Length)
                target.Write(zeros, 0, (int)Math.Min(zeros.Length, length - written));
        }

        return stream.ToArray();
    }

    private static byte[] Zip(params string[] names)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            foreach (var name in names)
            {
                var entry = archive.CreateEntry(name);

                using var target = entry.Open();

                target.Write(Content);
            }
        }

        return stream.ToArray();
    }

    private FontInstaller Installer(params string[] addresses)
    {
        var settings = new AddonSettings
        {
            FontsDirectory = directory,
            Fonts = addresses
        };

        return new FontInstaller(new HttpClient(handler), settings, NullLogger<FontInstaller>.Instance);
    }
}
