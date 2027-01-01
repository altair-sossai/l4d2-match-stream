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
    BroadcastAnnouncer announcer,
    HubSettings hubSettings,
    GameSettings gameSettings,
    CaptureSettings captureSettings,
    TimeProvider time,
    ILogger<StreamDirector> logger)
{
    private BroadcastPlan? plan;
    private ServerLive? serverLive;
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
    private GameState previousGameState;
    private int broadcastsOfTheMatch;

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
            serverLive = plan is null ? null : await hub.LiveAsync(plan.Server, cancellationToken);
            detector.Observe(plan, serverLive, now);
            nextPoll = now + hubSettings.PollInterval;
        }

        if (!detector.IsActive)
            broadcastsOfTheMatch = 0;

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

        // What fails to close here is closed by the next stop, but there is no next one when the service itself is ending: the broadcast is ended either way.
        try
        {
            await encoder.StopAsync(cancellationToken);
            await game.StopAsync(cancellationToken);
            await publisher.StopAsync(cancellationToken);
        }
        finally
        {
            await EndBroadcastAsync(cancellationToken);
        }

        State = SessionState.Idle;
    }

    private async Task IdleAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!detector.IsActive || serverLive is null || plan is null || !serverLive.Server.HasAddress())
            return;

        // A match that used all its broadcasts waits for the next match: the game is not opened for a broadcast that cannot start.
        if (broadcastsOfTheMatch >= plan.BroadcastsPerMatch())
            return;

        server = serverLive.Server;
        address = serverLive.Server.Address;

        // The picture is chosen once for the whole broadcast: the game and the capture have to agree on its size.
        video = plan.VideoOr(captureSettings.Video);
        startCommands = gameSettings.StartCommands.Select(video.Fill).ToArray();

        await game.StopAsync(cancellationToken);

        StartGame();

        deadline = now + gameSettings.StartTimeout;
        nextCheck = now + gameSettings.CheckInterval;
        State = SessionState.Starting;

        logger.LogInformation("A match started on {Server}. Joining {Address}.", server.Name, address);
    }

    private async Task StartingAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!detector.IsActive)
        {
            await StopAsync(cancellationToken);

            return;
        }

        if (now < nextCheck)
            return;

        nextCheck = now + gameSettings.CheckInterval;

        if (server is not null && plan is not null && await game.StateAsync(cancellationToken) == GameState.Playing)
        {
            // A game that joined has the whole time again: a broadcast that is refused keeps it here, and a map that loads meanwhile is not a game that never joined.
            deadline = now + gameSettings.StartTimeout;

            await GoLiveAsync(server, plan, now, cancellationToken);

            return;
        }

        if (now < deadline)
            return;

        logger.LogWarning("The game did not join the server in time and will be started again.");

        await StopAsync(cancellationToken);
    }

    private async Task GoLiveAsync(ServerSummary playing, BroadcastPlan current, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await SendCommandsAsync(cancellationToken);

        if (broadcast is null)
        {
            delay = current.Delay();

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

            broadcastsOfTheMatch++;

            logger.LogInformation("The broadcast \"{Title}\" started. It reaches the viewers {Delay} late.", description.Title, delay);
        }

        await publisher.StopAsync(cancellationToken);

        // The publisher empties the folder of the capture when it starts, so it goes first.
        publisher.Start(broadcast.IngestUrl, delay);
        encoder.Start(video);

        previousGameState = GameState.Playing;
        nextCheck = now;
        nextJoin = now;
        State = SessionState.Live;
    }

    private async Task LiveAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!detector.IsActive)
        {
            await StartDrainingAsync(now, cancellationToken);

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

        await WatchGameAsync(now, cancellationToken);

        if (broadcast is not null)
        {
            await journal.FollowAsync(broadcast, serverLive, cancellationToken);
            await announcer.FollowAsync(broadcast, cancellationToken);
        }

        if (announcer.IsOver)
            await StartOverAsync(now, cancellationToken);
    }

    // YouTube ends by itself a broadcast that stops receiving video, and never plays it again: what is sent from then on has no viewers. The match goes on in another broadcast, opened the way the first one was, so what it sends waits the whole delay again and nothing captured for the old one is in it.
    private async Task StartOverAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // A sending that falls and comes back without end would open one broadcast after the other: each one spends the daily quota of YouTube and leaves a short video on the channel.
        if (plan is not null && broadcastsOfTheMatch >= plan.BroadcastsPerMatch())
        {
            logger.LogError("YouTube ended the broadcast in the middle of the match, which already had {Broadcasts} broadcasts. The rest of the match is not broadcast.", broadcastsOfTheMatch);

            await StopAsync(cancellationToken);

            return;
        }

        logger.LogError("YouTube ended the broadcast in the middle of the match. The match goes on in a new one.");

        await encoder.StopAsync(cancellationToken);
        await publisher.StopAsync(cancellationToken);
        await EndBroadcastAsync(cancellationToken);

        deadline = now + gameSettings.StartTimeout;
        nextCheck = now;
        State = SessionState.Starting;
    }

    private async Task StartDrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await encoder.StopAsync(cancellationToken);
        await game.StopAsync(cancellationToken);

        publisher.Complete();

        deadline = now + delay + AppConsts.DrainGrace;
        State = SessionState.Draining;

        logger.LogInformation("The match ended. The broadcast goes on until what was captured is sent.");
    }

    private async Task WatchGameAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var state = await game.StateAsync(cancellationToken);

        if (state == GameState.Playing)
            await SendCommandsAsync(cancellationToken);

        // A game that has just left the server can be changing maps: it gets one check to come back by itself.
        if (state == GameState.Offline && previousGameState != GameState.Offline && game.IsRunning)
            nextJoin = now + gameSettings.CheckInterval;

        // A server that lost its match mode is the plain game again, where the account that broadcasts would take the place of a player. A site that does not answer says nothing about the server.
        var isThePlainGame = serverLive is not null && string.IsNullOrEmpty(serverLive.Server.Configuration);

        if (state == GameState.Offline && now >= nextJoin && !isThePlainGame)
        {
            await RejoinAsync(cancellationToken);

            nextJoin = now + gameSettings.JoinTimeout;
        }

        previousGameState = state;
    }

    private async Task RejoinAsync(CancellationToken cancellationToken)
    {
        logger.LogWarning("The game is not on the server. Joining {Address} again.", address);

        if (!game.IsRunning)
        {
            StartGame();

            return;
        }

        await game.SendAsync([AppConsts.ConnectCommand + address], cancellationToken);
    }

    private void StartGame()
    {
        game.Start(address, video);

        // A game that was just started is a new program, which lost what the start commands had set.
        startCommandsPending = startCommands.Length > 0;
    }

    private async Task SendCommandsAsync(CancellationToken cancellationToken)
    {
        if (startCommandsPending)
        {
            await game.SendAsync(startCommands, cancellationToken);

            startCommandsPending = false;
        }

        // The server can open its welcome window after the game is already on it, so these go at every check.
        await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);
    }

    private async Task DrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!publisher.IsDrained && now < deadline)
        {
            if (broadcast is not null)
            {
                await journal.FollowAsync(broadcast, null, cancellationToken);
                await announcer.FollowAsync(broadcast, cancellationToken);
            }

            return;
        }

        await StopAsync(cancellationToken);

        logger.LogInformation("The broadcast ended.");
    }

    private async Task EndBroadcastAsync(CancellationToken cancellationToken)
    {
        if (broadcast is null)
            return;

        await journal.CloseAsync(broadcast, cancellationToken);
        await announcer.CloseAsync(cancellationToken);

        try
        {
            await broadcasts.EndAsync(broadcast, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The broadcast could not be ended: {Message}", exception.Message);
        }

        broadcast = null;
    }
}
