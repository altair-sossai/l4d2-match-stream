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
    BroadcastJournal journal,
    HubSettings hubSettings,
    GameSettings gameSettings,
    CaptureSettings captureSettings,
    TimeProvider time,
    ILogger<StreamDirector> logger)
{
    private BroadcastPlan? plan;
    private ServerLive? live;
    private ServerSummary? server;
    private Broadcast? broadcast;
    private DateTimeOffset nextPlan;
    private DateTimeOffset nextPoll;
    private DateTimeOffset nextCheck;
    private DateTimeOffset nextJoin;
    private DateTimeOffset deadline;
    private string address = string.Empty;
    private VideoFormat video = captureSettings.Video;
    private string[] startCommands = [];
    private bool startCommandsPending;
    private TimeSpan delay;
    private GameState gameState;

    public SessionState State { get; private set; }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        if (now >= nextPlan)
        {
            plan = await hub.PlanAsync(cancellationToken) ?? plan;

            // Until the site answers once, it is asked again as often as the live state, not once in each step.
            nextPlan = now + (plan is null ? hubSettings.PollInterval : hubSettings.SettingsInterval);
        }

        if (now >= nextPoll)
        {
            live = plan is null ? null : await hub.LiveAsync(plan.Server, cancellationToken);
            detector.Observe(plan, live, now);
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
        if (!detector.IsActive || live is null || plan is null || !live.Server.HasAddress())
            return;

        server = live.Server;
        address = live.Server.Address;

        // The picture is chosen once for the whole broadcast: the game and the capture have to agree on its size.
        video = plan.VideoOr(captureSettings.Video);
        startCommands = gameSettings.StartCommands.Select(video.Fill).ToArray();

        await game.StopAsync(cancellationToken);

        game.Start(address, video);

        startCommandsPending = startCommands.Length > 0;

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

        if (server is not null && plan is not null && await game.StateAsync(cancellationToken) == GameState.Playing)
        {
            await GoLiveAsync(server, plan, now, cancellationToken);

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

    private async Task GoLiveAsync(ServerSummary playing, BroadcastPlan current, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (startCommandsPending)
        {
            await game.SendAsync(startCommands, cancellationToken);

            startCommandsPending = false;
        }

        await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);

        if (broadcast is null)
        {
            delay = TimeSpan.FromSeconds(Math.Clamp(current.DelayInSeconds, AppConsts.MinimumDelaySeconds, AppConsts.MaximumDelaySeconds));

            var description = journal.Open(playing, current, delay);

            try
            {
                broadcast = await broadcasts.StartAsync(current, description, cancellationToken);
            }
            catch
            {
                // Every attempt spends requests of the daily quota of YouTube, so a refused start waits before the next one.
                nextCheck = now + AppConsts.BroadcastRetryInterval;

                throw;
            }

            logger.LogInformation("The broadcast \"{Title}\" started. It reaches the viewers {Delay} late.", description.Title, delay);
        }

        await publisher.StopAsync(cancellationToken);

        publisher.Start(broadcast.IngestUrl, delay);
        encoder.Start(video);

        gameState = GameState.Playing;
        nextCheck = now;
        nextJoin = now;
        State = SessionState.Live;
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

            encoder.Start(video);
        }

        var state = await game.StateAsync(cancellationToken);

        // A game started again during the broadcast is a new program, which lost what these commands had set.
        if (state == GameState.Playing && startCommandsPending)
        {
            await game.SendAsync(startCommands, cancellationToken);

            startCommandsPending = false;
        }

        // The server can open its welcome window after the game is already on it, so the commands go at every check.
        if (state == GameState.Playing)
            await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);

        if (state == GameState.Offline && gameState != GameState.Offline && game.IsRunning)
            nextJoin = now + gameSettings.CheckInterval;

        if (state == GameState.Offline && now >= nextJoin)
        {
            await RejoinAsync(cancellationToken);

            nextJoin = now + gameSettings.JoinTimeout;
        }

        gameState = state;

        if (broadcast is not null)
            await journal.FollowAsync(broadcast, live, cancellationToken);
    }

    private async Task RejoinAsync(CancellationToken cancellationToken)
    {
        logger.LogWarning("The game is not on the server. Joining {Address} again.", address);

        if (!game.IsRunning)
        {
            game.Start(address, video);

            startCommandsPending = startCommands.Length > 0;

            return;
        }

        await game.SendAsync([AppConsts.ConnectCommand + address], cancellationToken);
    }

    private async Task DrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!publisher.IsDrained && now < deadline)
        {
            if (broadcast is not null)
                await journal.FollowAsync(broadcast, null, cancellationToken);

            return;
        }

        await publisher.StopAsync(cancellationToken);
        await EndBroadcastAsync(cancellationToken);

        State = SessionState.Idle;

        logger.LogInformation("The broadcast ended.");
    }

    private async Task EndBroadcastAsync(CancellationToken cancellationToken)
    {
        if (broadcast is null)
            return;

        await journal.CloseAsync(broadcast, cancellationToken);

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
}
