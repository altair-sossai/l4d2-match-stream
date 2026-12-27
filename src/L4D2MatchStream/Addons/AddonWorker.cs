using L4D2MatchStream.Game;

namespace L4D2MatchStream.Addons;

public class AddonWorker(WorkshopInstaller workshop, FontInstaller fonts, ChatFontInstaller chatFont, IGameClient game, TimeProvider time, ILogger<AddonWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = AppConsts.AddonsBusyInterval;

            // A download during a match would take the connection the broadcast needs.
            if (!game.IsRunning)
                wait = await InstallAsync(stoppingToken) ? AppConsts.AddonsInterval : AppConsts.AddonsRetryInterval;

            await Task.Delay(wait, time, stoppingToken);
        }
    }

    private async Task<bool> InstallAsync(CancellationToken cancellationToken)
    {
        try
        {
            var fontsInstalled = await fonts.InstallAsync(cancellationToken);
            var addonsInstalled = await workshop.InstallAsync(cancellationToken);
            var chatFontInstalled = chatFont.Install();

            return fontsInstalled && addonsInstalled && chatFontInstalled;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "The addons could not be installed and will be tried again.");

            return false;
        }
    }
}
