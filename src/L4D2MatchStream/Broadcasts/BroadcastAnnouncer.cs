using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub;

namespace L4D2MatchStream.Broadcasts;

public class BroadcastAnnouncer(
    IHubClient hub,
    IBroadcastService broadcasts,
    TimeProvider time,
    ILogger<BroadcastAnnouncer> logger)
{
    private DateTimeOffset nextReport;
    private bool onAir;
    private int embedTries = AppConsts.EmbedTries;

    public async Task FollowAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        if (broadcast.Id is null || now < nextReport)
            return;

        nextReport = now + AppConsts.OnAirReportInterval;

        // The video reaches YouTube only after the delay, and the site shows it to its visitors: it is told once YouTube plays it.
        if (!onAir)
        {
            try
            {
                onAir = await broadcasts.IsLiveAsync(broadcast, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning("YouTube did not say whether the broadcast is on the air: {Message}", exception.Message);
            }

            if (onAir)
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
        if (onAir)
            await hub.OnAirAsync(broadcast.Id, cancellationToken);
    }

    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        nextReport = default;
        embedTries = AppConsts.EmbedTries;

        if (!onAir)
            return;

        onAir = false;

        await hub.OffAirAsync(cancellationToken);
    }
}
