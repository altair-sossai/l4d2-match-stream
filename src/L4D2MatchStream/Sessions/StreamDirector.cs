using System.Globalization;
using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Game;
using L4D2MatchStream.Game.Enums;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Matches;
using L4D2MatchStream.Publishing;
using L4D2MatchStream.Sessions.Enums;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Sessions;

public class StreamDirector(
    IHubClient hub,
    MatchDetector detector,
    IGameClient game,
    ICaptureEncoder encoder,
    IStreamPublisher publisher,
    IBroadcastService broadcasts,
    HubSettings hubSettings,
    GameSettings gameSettings,
    BroadcastSettings broadcastSettings,
    TimeProvider time,
    ILogger<StreamDirector> logger)
{
    private ServerLive? live;
    private ServerSummary? server;
    private Broadcast? broadcast;
    private DateTimeOffset nextPoll;
    private DateTimeOffset nextCheck;
    private DateTimeOffset nextJoin;
    private DateTimeOffset deadline;
    private string address = string.Empty;
    private TimeSpan delay;
    private GameState gameState;

    public SessionState State { get; private set; }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        if (now >= nextPoll)
        {
            live = await hub.LiveAsync(cancellationToken);
            detector.Observe(live, now);
            nextPoll = now + hubSettings.PollInterval;
        }

        switch (State)
        {
            case SessionState.Idle:
                await IdleAsync(now, cancellationToken);
                break;
            case SessionState.Starting:
                await StartingAsync(now, cancellationToken);
                break;
            case SessionState.Live:
                await LiveAsync(now, cancellationToken);
                break;
            case SessionState.Draining:
                await DrainingAsync(now, cancellationToken);
                break;
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (State == SessionState.Idle)
            return;

        await encoder.StopAsync(cancellationToken);
        await game.StopAsync(cancellationToken);
        await publisher.StopAsync(cancellationToken);
        await EndBroadcastAsync(cancellationToken);

        State = SessionState.Idle;
    }

    private async Task IdleAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!detector.IsActive || live is null || !live.Server.HasAddress())
            return;

        server = live.Server;
        address = live.Server.Address;

        await game.StopAsync(cancellationToken);

        game.Start(address);

        deadline = now + gameSettings.StartTimeout;
        nextCheck = now + gameSettings.CheckInterval;
        State = SessionState.Starting;

        logger.LogInformation("A match started on {Server}. Joining {Address}.", server.Name, address);
    }

    private async Task StartingAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!detector.IsActive)
        {
            await game.StopAsync(cancellationToken);
            await publisher.StopAsync(cancellationToken);
            await EndBroadcastAsync(cancellationToken);

            State = SessionState.Idle;

            return;
        }

        if (now < nextCheck)
            return;

        nextCheck = now + gameSettings.CheckInterval;

        if (await game.StateAsync(cancellationToken) == GameState.Playing)
        {
            await GoLiveAsync(now, cancellationToken);

            return;
        }

        if (now < deadline)
            return;

        logger.LogWarning("The game did not join the server in time and will be started again.");

        await game.StopAsync(cancellationToken);
        await publisher.StopAsync(cancellationToken);
        await EndBroadcastAsync(cancellationToken);

        State = SessionState.Idle;
    }

    private async Task GoLiveAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var description = new BroadcastDescription
        {
            Title = Title()
        };

        await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);

        if (broadcast is null)
        {
            var seconds = live?.Broadcast?.DelayInSeconds ?? broadcastSettings.Delay.TotalSeconds;

            delay = TimeSpan.FromSeconds(Math.Clamp(seconds, AppConsts.MinimumDelaySeconds, AppConsts.MaximumDelaySeconds));
            broadcast = await broadcasts.StartAsync(description, cancellationToken);
        }

        await publisher.StopAsync(cancellationToken);

        publisher.Start(broadcast.IngestUrl, delay);
        encoder.Start();

        gameState = GameState.Playing;
        nextCheck = now;
        nextJoin = now;
        State = SessionState.Live;

        logger.LogInformation("The broadcast \"{Title}\" started. It reaches the viewers {Delay} late.", description.Title, delay);
    }

    private async Task LiveAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!detector.IsActive)
        {
            await encoder.StopAsync(cancellationToken);
            await game.StopAsync(cancellationToken);

            publisher.Complete();

            deadline = now + delay + AppConsts.DrainGrace;
            State = SessionState.Draining;

            logger.LogInformation("The match ended. The broadcast goes on until what was captured is sent.");

            return;
        }

        if (now < nextCheck)
            return;

        nextCheck = now + gameSettings.CheckInterval;

        if (!encoder.IsCapturing())
        {
            await encoder.StopAsync(cancellationToken);

            encoder.Start();
        }

        var state = await game.StateAsync(cancellationToken);

        if (state == GameState.Playing && gameState != GameState.Playing)
            await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);

        if (state == GameState.Offline && gameState != GameState.Offline && game.IsRunning)
            nextJoin = now + gameSettings.CheckInterval;

        if (state == GameState.Offline && now >= nextJoin)
        {
            await RejoinAsync(cancellationToken);

            nextJoin = now + gameSettings.JoinTimeout;
        }

        gameState = state;
    }

    private async Task RejoinAsync(CancellationToken cancellationToken)
    {
        logger.LogWarning("The game is not on the server. Joining {Address} again.", address);

        if (!game.IsRunning)
        {
            game.Start(address);

            return;
        }

        await game.SendAsync([AppConsts.ConnectCommand + address], cancellationToken);
    }

    private async Task DrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!publisher.IsDrained && now < deadline)
            return;

        await publisher.StopAsync(cancellationToken);
        await EndBroadcastAsync(cancellationToken);

        State = SessionState.Idle;

        logger.LogInformation("The broadcast ended.");
    }

    private async Task EndBroadcastAsync(CancellationToken cancellationToken)
    {
        if (broadcast is null)
            return;

        try
        {
            await broadcasts.EndAsync(broadcast, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The broadcast could not be ended: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The broadcast could not be ended: the answer took too long.");
        }

        broadcast = null;
    }

    private string Title()
    {
        var localNow = time.GetLocalNow();
        var date = localNow.ToString(AppConsts.TitleDateFormat, CultureInfo.InvariantCulture);
        var withServer = broadcastSettings.Title.Replace(AppConsts.ServerPlaceholder, server?.Name);
        var withCampaign = withServer.Replace(AppConsts.CampaignPlaceholder, server?.Campaign);

        var withDate = withCampaign.Replace(AppConsts.DatePlaceholder, date);
        var withoutOpening = withDate.Replace(AppConsts.TitleOpeningBracket, string.Empty);
        var title = withoutOpening.Replace(AppConsts.TitleClosingBracket, string.Empty);

        return title.Length > AppConsts.TitleMaxLength ? title[..AppConsts.TitleMaxLength] : title;
    }
}
