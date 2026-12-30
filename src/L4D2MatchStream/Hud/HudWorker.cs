namespace L4D2MatchStream.Hud;

public class HudWorker(IBroadcastHud hud, TimeProvider time) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            hud.Refresh();

            await Task.Delay(AppConsts.HudRefreshInterval, time, stoppingToken);
        }
    }
}
