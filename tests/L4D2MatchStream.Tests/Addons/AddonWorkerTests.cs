using L4D2MatchStream.Addons;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Addons;

[TestClass]
public class AddonWorkerTests
{
    private const string Hud = "545743473";
    private const int ChecksWithTheGameOpen = 3;

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(20);

    private readonly FakeHttpHandler handler = new();
    private readonly FakeGameClient game = new();
    private readonly FakeTimeProvider time = new(Clock.Start);
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();

    [TestCleanup]
    public void RemoveTheFolderOfTheAddons()
    {
        directory.Delete(true);
    }

    [TestMethod]
    public async Task NothingIsDownloadedWhileTheGameIsOpen()
    {
        var settings = new AddonSettings
        {
            Directory = directory.FullName,
            Workshop = [Hud]
        };

        var workshop = new WorkshopInstaller(new HttpClient(handler), settings, NullLogger<WorkshopInstaller>.Instance);
        var fonts = new FontInstaller(new HttpClient(handler), settings, NullLogger<FontInstaller>.Instance);
        var chatFont = new ChatFontInstaller(settings, NullLogger<ChatFontInstaller>.Instance);
        var worker = new AddonWorker(workshop, fonts, chatFont, game, time, NullLogger<AddonWorker>.Instance);

        game.IsRunning = true;

        await worker.StartAsync(CancellationToken.None);

        // The worker runs on other threads: each check of the open game gets room to run before the clock moves again.
        for (var check = 0; check < ChecksWithTheGameOpen; check++)
        {
            await Task.Delay(Pause);

            time.Advance(AppConsts.AddonsBusyInterval);
        }

        var askedWhileOpen = handler.Requests.Count;

        game.IsRunning = false;

        await Clock.AdvanceUntilAsync(time, () => handler.Requests.Count > 0);
        await worker.StopAsync(CancellationToken.None);

        Assert.AreEqual(0, askedWhileOpen);
        Assert.IsNotEmpty(handler.Requests);
    }
}
