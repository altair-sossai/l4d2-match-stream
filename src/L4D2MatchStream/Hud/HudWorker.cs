namespace L4D2MatchStream.Hud;

public class HudWorker(IBroadcastHud hud, TimeProvider time) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // A delay after each drawing would add the time of the drawing, and the seconds on the screen would not all last the same.
        using var timer = new PeriodicTimer(AppConsts.HudRefreshInterval, time);

        do
            hud.Refresh();
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
