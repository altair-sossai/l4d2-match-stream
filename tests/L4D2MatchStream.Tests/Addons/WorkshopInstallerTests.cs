using System.Net;
using L4D2MatchStream.Addons;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Addons;

[TestClass]
public class WorkshopInstallerTests
{
    private const string Hud = "545743473";
    private const string Sky = "1985052342";
    private const string HudFile = "workshop_545743473.vpk";
    private const string SkyFile = "workshop_1985052342.vpk";
    private const string HudAddress = "https://cdn.example.com/ugc/1/hud/";
    private const long UpdatedAt = 1446340596;
    private const long TooLong = 8 * 1024 * 1024;

    private static readonly byte[] Content = [1, 2, 3, 4, 5];
    private static readonly byte[] NewContent = [9, 8, 7, 6, 5];

    private readonly FakeHttpHandler handler = new();
    private readonly string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    [TestInitialize]
    public void CreateTheFolderOfTheAddons()
    {
        Directory.CreateDirectory(directory);
    }

    [TestCleanup]
    public void RemoveTheFolderOfTheAddons()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, true);
    }

    [TestMethod]
    public async Task AnAddonOfTheListIsDownloadedFromTheAddressSteamGives()
    {
        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, Content);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        var asked = handler.Requests[0];
        var file = new FileInfo(Path.Combine(directory, HudFile));

        Assert.IsTrue(installed);
        Assert.AreEqual(HttpMethod.Post, asked.Method);
        Assert.AreEqual("itemcount=1&publishedfileids%5B0%5D=545743473", asked.Body);
        Assert.AreEqual(HudAddress, handler.Requests[1].Url);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(file.FullName));
        Assert.AreEqual(DateTimeOffset.FromUnixTimeSeconds(UpdatedAt).UtcDateTime, file.LastWriteTimeUtc);
        Assert.HasCount(1, Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task AnAddonThatIsUpToDateIsNotDownloadedAgain()
    {
        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, Content);
        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));

        await Installer(Hud).InstallAsync(CancellationToken.None);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        Assert.HasCount(3, handler.Requests);
    }

    [TestMethod]
    public async Task AnAddonThatItsAuthorUpdatedIsDownloadedAgain()
    {
        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, Content);
        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, NewContent.Length, UpdatedAt + 60));
        handler.Answer(HttpStatusCode.OK, NewContent);

        await Installer(Hud).InstallAsync(CancellationToken.None);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        CollectionAssert.AreEqual(NewContent, File.ReadAllBytes(Path.Combine(directory, HudFile)));
    }

    [TestMethod]
    public async Task AnAddonThatLeftTheListIsRemovedAndOneCopiedByHandStays()
    {
        File.WriteAllBytes(Path.Combine(directory, SkyFile), Content);
        File.WriteAllBytes(Path.Combine(directory, SkyFile + ".part"), Content);
        File.WriteAllBytes(Path.Combine(directory, "copied_by_hand.vpk"), Content);

        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, Content);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        var names = Directory.GetFiles(directory)
            .Select(Path.GetFileName)
            .Order()
            .ToList();

        Assert.IsTrue(installed);
        CollectionAssert.AreEqual(new[] { "copied_by_hand.vpk", HudFile }, names);
    }

    [TestMethod]
    public async Task AnEmptyListRemovesTheAddonsWithoutAskingSteam()
    {
        File.WriteAllBytes(Path.Combine(directory, SkyFile), Content);

        var installed = await Installer().InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        Assert.IsEmpty(handler.Requests);
        Assert.IsEmpty(Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task ADownloadWithAnotherSizeIsDiscardedAndTheInstalledAddonStays()
    {
        File.WriteAllBytes(Path.Combine(directory, HudFile), Content);

        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, 9, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, NewContent);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(Path.Combine(directory, HudFile)));
        Assert.HasCount(1, Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task ADownloadThatGoesPastTheSizeSteamGaveIsStoppedAndTheInstalledAddonStays()
    {
        File.WriteAllBytes(Path.Combine(directory, HudFile), Content);

        var answer = new CountedStream(TooLong);

        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, 9, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, answer);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.IsLessThan(TooLong, answer.BytesRead);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(Path.Combine(directory, HudFile)));
        Assert.HasCount(1, Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task ADownloadThatFailsKeepsTheInstalledAddon()
    {
        File.WriteAllBytes(Path.Combine(directory, HudFile), Content);

        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, 9, UpdatedAt));
        handler.Answer(HttpStatusCode.NotFound, NewContent);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(Path.Combine(directory, HudFile)));
        Assert.HasCount(1, Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task WithoutAnAnswerOfSteamNothingIsInstalledOrRemoved()
    {
        File.WriteAllBytes(Path.Combine(directory, SkyFile), Content);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.IsTrue(File.Exists(Path.Combine(directory, SkyFile)));
    }

    [TestMethod]
    [DataRow(""" { "publishedfileid": "545743473", "result": 9 } """)]
    [DataRow(""" { "publishedfileid": "545743473", "result": 1, "consumer_app_id": 730, "file_url": "https://cdn.example.com/ugc/1/hud/", "file_size": "5", "time_updated": 1446340596 } """)]
    [DataRow(""" { "publishedfileid": "545743473", "result": 1, "consumer_app_id": 550, "file_url": "http://cdn.example.com/ugc/1/hud/", "file_size": "5", "time_updated": 1446340596 } """)]
    [DataRow(""" { "publishedfileid": "545743473", "result": 1, "consumer_app_id": 550, "file_url": "", "file_size": "5", "time_updated": 1446340596 } """)]
    public async Task AnItemSteamGivesNoFileOfTheGameForIsNotDownloaded(string details)
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "response": { "publishedfiledetails": [ {{details}} ] } }""");

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.HasCount(1, handler.Requests);
        Assert.IsEmpty(Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task AnItemThatIsNotANumberNeverReachesSteamNorTheFolder()
    {
        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, Content);

        var installed = await Installer("../outside", Hud).InstallAsync(CancellationToken.None);

        Assert.IsTrue(installed);
        Assert.AreEqual("itemcount=1&publishedfileids%5B0%5D=545743473", handler.Requests[0].Body);
        Assert.HasCount(1, Directory.GetFiles(directory));
    }

    [TestMethod]
    public async Task AnItemThatSteamDidNotAnswerAboutKeepsItsFile()
    {
        File.WriteAllBytes(Path.Combine(directory, SkyFile), Content);

        handler.Answer(HttpStatusCode.OK, Details(Hud, 550, HudAddress, Content.Length, UpdatedAt));
        handler.Answer(HttpStatusCode.OK, Content);

        var installed = await Installer(Hud, Sky).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.IsTrue(File.Exists(Path.Combine(directory, SkyFile)));
        Assert.IsTrue(File.Exists(Path.Combine(directory, HudFile)));
    }

    [TestMethod]
    public async Task AGameThatIsNotInstalledYetIsTriedAgainLater()
    {
        Directory.Delete(directory);

        var installed = await Installer(Hud).InstallAsync(CancellationToken.None);

        Assert.IsFalse(installed);
        Assert.IsEmpty(handler.Requests);
        Assert.IsFalse(Directory.Exists(directory));
    }

    private static string Details(string id, int game, string address, long size, long updatedAt)
    {
        return $$"""
            { "response": { "result": 1, "resultcount": 1, "publishedfiledetails": [
              { "publishedfileid": "{{id}}", "result": 1, "consumer_app_id": {{game}}, "title": "An addon", "file_url": "{{address}}", "file_size": "{{size}}", "time_updated": {{updatedAt}} }
            ] } }
            """;
    }

    private WorkshopInstaller Installer(params string[] items)
    {
        var settings = new AddonSettings
        {
            Directory = directory,
            Workshop = items
        };

        return new WorkshopInstaller(new HttpClient(handler), settings, NullLogger<WorkshopInstaller>.Instance);
    }
}
