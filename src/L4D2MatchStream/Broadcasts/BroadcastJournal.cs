using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Broadcasts;

public class BroadcastJournal(
    IHubClient hub,
    IBroadcastService broadcasts,
    BroadcastWriter writer,
    HubSettings hubSettings,
    TimeProvider time,
    ILogger<BroadcastJournal> logger)
{
    private readonly Dictionary<int, MatchDetails> matches = [];
    private readonly Queue<ScheduledDescription> scheduled = new();
    private ServerSummary? server;
    private BroadcastPlan? plan;
    private BroadcastDescription? written;
    private BroadcastDescription? wanted;
    private BroadcastDescription? sent;
    private DateTimeOffset startedAt;
    private DateTimeOffset nextRead;
    private DateTimeOffset nextSend;
    private TimeSpan delay;

    public BroadcastDescription Open(ServerSummary playing, BroadcastPlan current, TimeSpan viewersDelay)
    {
        matches.Clear();
        scheduled.Clear();

        server = playing;
        plan = current;
        delay = viewersDelay;
        startedAt = time.GetLocalNow();
        nextRead = startedAt + hubSettings.MatchesInterval;
        nextSend = startedAt;

        var description = writer.Write(current, playing, startedAt, []);

        written = description;
        wanted = description;
        sent = description;

        return description;
    }

    public async Task FollowAsync(Broadcast broadcast, ServerLive? live, CancellationToken cancellationToken)
    {
        if (server is null || plan is null)
            return;

        var now = time.GetUtcNow();

        if (live is not null)
            server = live.Server;

        if (now >= nextRead)
        {
            await ReadMatchesAsync(plan.Server, cancellationToken);

            nextRead = now + hubSettings.MatchesInterval;
        }

        var description = writer.Write(plan, server, startedAt, Newest());

        if (description != written)
        {
            var later = new ScheduledDescription
            {
                Due = now + delay,
                Description = description
            };

            scheduled.Enqueue(later);

            written = description;
        }

        // What happens in the game reaches the viewers late, and so does what the title says about it.
        while (scheduled.TryPeek(out var next) && next.Due <= now)
        {
            wanted = next.Description;

            scheduled.Dequeue();
        }

        if (wanted == sent || now < nextSend)
            return;

        nextSend = now + AppConsts.DescriptionSendInterval;

        await SendAsync(broadcast, cancellationToken);
    }

    public async Task CloseAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (server is null || plan is null)
            return;

        await ReadMatchesAsync(plan.Server, cancellationToken);

        scheduled.Clear();

        wanted = writer.Write(plan, server, startedAt, Newest());

        // No server means the journal is closed: nothing is followed or closed again until it is opened.
        server = null;

        if (wanted != sent)
            await SendAsync(broadcast, cancellationToken);
    }

    private async Task ReadMatchesAsync(string publicId, CancellationToken cancellationToken)
    {
        var summaries = await hub.MatchesAsync(publicId, cancellationToken);

        if (summaries is null)
            return;

        var played = summaries
            .Where(summary => summary.LastMapAt >= startedAt)
            .ToList();

        var gone = matches.Keys
            .Except(played.Select(summary => summary.Id))
            .ToList();

        foreach (var id in gone)
            matches.Remove(id);

        foreach (var summary in played)
        {
            if (matches.TryGetValue(summary.Id, out var known) && known.LastMapAt == summary.LastMapAt)
                continue;

            var details = await hub.MatchAsync(summary.Id, cancellationToken);

            if (details is not null)
                matches[summary.Id] = details;
        }
    }

    private List<MatchDetails> Newest()
    {
        return matches.Values
            .OrderByDescending(match => match.LastMapAt)
            .ToList();
    }

    private async Task SendAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (wanted is null)
            return;

        try
        {
            await broadcasts.UpdateAsync(broadcast, wanted, cancellationToken);

            sent = wanted;

            logger.LogInformation("The title of the broadcast became \"{Title}\".", wanted.Title);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The title and the description of the broadcast could not be changed: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The title and the description of the broadcast could not be changed: the answer took too long.");
        }
    }
}
