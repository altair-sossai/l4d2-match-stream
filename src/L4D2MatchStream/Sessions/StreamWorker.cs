namespace L4D2MatchStream.Sessions;

public class StreamWorker(StreamDirector director, TimeProvider time, ILogger<StreamWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await director.TickAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "The broadcast step failed and will be tried again.");
            }

            await Task.Delay(AppConsts.TickInterval, time, stoppingToken);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await director.StopAsync(cancellationToken);
    }
}
