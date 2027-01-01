using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Publishing;

namespace L4D2MatchStream.Broadcasts;

public class BroadcastAnnouncer(
    IHubClient hub,
    IBroadcastService broadcasts,
    IStreamPublisher publisher,
    TimeProvider time,
    ILogger<BroadcastAnnouncer> logger)
{
    private DateTimeOffset nextReport;
    private DateTimeOffset nextStatus;
    private DateTimeOffset? startedAt;
    private bool onAir;
    private int embedTries = AppConsts.EmbedTries;

    public bool IsOver { get; private set; }

    public async Task FollowAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        if (broadcast.Id is null || now < nextReport)
            return;

        nextReport = now + AppConsts.OnAirReportInterval;

        // The video reaches YouTube only after the delay, and the site shows it to its visitors: it is told once YouTube plays it. YouTube goes on being asked after that, less often, because it ends by itself a broadcast that stops receiving video.
        if (!onAir || startedAt is null || now >= nextStatus)
        {
            var wasOnAir = onAir;

            nextStatus = now + AppConsts.OnAirStatusInterval;

            try
            {
                var status = await broadcasts.LiveStatusAsync(broadcast, cancellationToken);

                onAir = onAir || status.Stage == BroadcastStage.Live;
                startedAt = status.StartedAt ?? startedAt;
                IsOver = status.Stage == BroadcastStage.Over;
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning("YouTube did not say whether the broadcast is on the air: {Message}", exception.Message);
            }

            if (onAir && !wasOnAir)
                logger.LogInformation("The broadcast is on the air. The site is told while it lasts.");
        }

        // The site plays the broadcast on the page of the server. YouTube refuses a broadcast created with embedding and ignores the wish on a video that is not on the air yet, so it is asked from now on, at each report, until YouTube accepts or the tries run out. A refusal leaves the site with the picture of the broadcast and the way to YouTube.
        if (onAir && embedTries > 0)
        {
            embedTries--;

            try
            {
                await broadcasts.AllowOnOtherSitesAsync(broadcast, cancellationToken);

                embedTries = 0;
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning("YouTube did not let the broadcast be played on other sites: {Message}", exception.Message);
            }
        }

        // The site forgets a broadcast it stops hearing about, so it is told again at every report.
        if (!onAir)
            return;

        var opening = publisher.Opening;
        var position = opening?.StreamStartedAt + opening?.SentBefore - startedAt;

        // Where the video is at a moment of the match is what lets the site cut a stretch of it: the video starts when YouTube puts it on the air, what was captured is only sent after the delay, and the time the stream was stopped is not in it.
        var report = new OnAirReport
        {
            VideoId = broadcast.Id,
            CapturedAt = position is null ? null : opening?.CapturedAt,
            PositionInSeconds = position?.TotalSeconds
        };

        await hub.OnAirAsync(report, cancellationToken);
    }

    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        nextReport = default;
        embedTries = AppConsts.EmbedTries;
        startedAt = null;
        IsOver = false;

        if (!onAir)
            return;

        onAir = false;

        await hub.OffAirAsync(cancellationToken);
    }
}
