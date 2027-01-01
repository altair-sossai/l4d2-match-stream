using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Models;

namespace L4D2MatchStream.Broadcasts;

public class YouTubeBroadcastService(HttpClient http, IHubClient hub, TimeProvider time, ILogger<YouTubeBroadcastService> logger) : IBroadcastService
{
    public async Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken)
    {
        var token = await TokenAsync(cancellationToken);
        var stream = await FindStreamAsync(token, plan.Server, cancellationToken) ?? await CreateStreamAsync(token, plan.Server, cancellationToken);
        var scheduledAt = time.GetUtcNow();
        var id = await CreateBroadcastAsync(token, plan.Privacy, description, scheduledAt, cancellationToken);
        var bindUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeBindUrl, id, stream.Id);

        try
        {
            await SendAsync(HttpMethod.Post, bindUrl, token, null, cancellationToken);
        }
        catch (HttpRequestException)
        {
            // Whoever asked for the broadcast never learns of one that failed here, and asks for another: each try would leave one more on the channel, waiting for a video that never comes.
            try
            {
                await DeleteAsync(id, token, cancellationToken);

                logger.LogInformation("The broadcast that could not be bound to its stream was removed from YouTube.");
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning("The broadcast that could not be bound to its stream stays on the channel: {Message}", exception.Message);
            }

            throw;
        }

        return new Broadcast
        {
            Id = id,
            ScheduledAt = scheduledAt,
            IngestUrl = stream.IngestUrl
        };
    }

    public async Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken)
    {
        if (broadcast.Id is null || broadcast.ScheduledAt is null)
            return;

        var token = await TokenAsync(cancellationToken);
        var scheduledAt = broadcast.ScheduledAt.Value;

        var body = new JsonObject
        {
            ["id"] = broadcast.Id,
            ["snippet"] = Snippet(description, scheduledAt)
        };

        await SendAsync(HttpMethod.Put, AppConsts.YouTubeSnippetUrl, token, body, cancellationToken);
    }

    public async Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (broadcast.Id is null)
            return new LiveStatus();

        var token = await TokenAsync(cancellationToken);

        return await StatusAsync(broadcast.Id, token, cancellationToken);
    }

    public async Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (broadcast.Id is null)
            return;

        var token = await TokenAsync(cancellationToken);
        var videoUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeVideoUrl, broadcast.Id);
        var items = await ItemsAsync(videoUrl, token, cancellationToken);
        var video = items.FirstOrDefault() ?? throw new HttpRequestException("YouTube does not know the video of the broadcast.");
        var status = video["status"]?.AsObject() ?? [];

        if (status["privacyStatus"] is null)
            throw new HttpRequestException("YouTube sent the video of the broadcast without its privacy.");

        var wish = new JsonObject
        {
            ["selfDeclaredMadeForKids"] = false
        };

        // YouTube takes what is left out of the status as a wish for its default, so what the channel chose goes back as it was read.
        foreach (var field in AppConsts.YouTubeVideoStatusFields)
            if (status[field] is { } value)
                wish[field] = value.DeepClone();

        wish["embeddable"] = true;

        var body = new JsonObject
        {
            ["id"] = broadcast.Id,
            ["status"] = wish
        };

        var changed = await SendAsync(HttpMethod.Put, AppConsts.YouTubeVideoStatusUrl, token, body, cancellationToken);
        var embeddable = changed["status"]?["embeddable"]?.GetValue<bool>() ?? false;

        // YouTube answers a wish it does not grant as if it had: the answer tells what the video became.
        if (!embeddable)
            throw new HttpRequestException("YouTube answered without allowing the video on other sites.");
    }

    public async Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (broadcast.Id is null)
            return;

        var token = await TokenAsync(cancellationToken);
        var status = await StatusAsync(broadcast.Id, token, cancellationToken);

        // YouTube has nothing to finish in a broadcast it never played. Left as upcoming, it would keep the stream of the server, where the next match sends its video.
        if (status.Stage == BroadcastStage.Upcoming)
        {
            await DeleteAsync(broadcast.Id, token, cancellationToken);

            logger.LogInformation("The broadcast never went on the air and was removed from YouTube.");

            return;
        }

        if (status.Stage == BroadcastStage.Over)
            return;

        var completeUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeCompleteUrl, broadcast.Id);

        await SendAsync(HttpMethod.Post, completeUrl, token, null, cancellationToken);
    }

    private async Task<string> TokenAsync(CancellationToken cancellationToken)
    {
        var token = await hub.YouTubeTokenAsync(cancellationToken) ?? throw new HttpRequestException("The site gave no access to YouTube.");

        return token.AccessToken;
    }

    private async Task<LiveStatus> StatusAsync(string id, string token, CancellationToken cancellationToken)
    {
        var statusUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeStatusUrl, id);
        var items = await ItemsAsync(statusUrl, token, cancellationToken);

        var item = items.FirstOrDefault();
        var lifeCycle = item?["status"]?["lifeCycleStatus"]?.GetValue<string>();
        var startTime = item?["snippet"]?["actualStartTime"]?.GetValue<string>();
        var hasStartTime = DateTimeOffset.TryParse(startTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var startedAt);

        // Only what YouTube says in so many words moves a broadcast: one that is starting, or that YouTube does not know, is neither upcoming nor over.
        var stage = lifeCycle switch
        {
            AppConsts.YouTubeCreatedStatus or AppConsts.YouTubeReadyStatus => BroadcastStage.Upcoming,
            AppConsts.YouTubeLiveStatus => BroadcastStage.Live,
            AppConsts.YouTubeCompleteStatus => BroadcastStage.Over,
            _ => BroadcastStage.Unknown
        };

        return new LiveStatus
        {
            Stage = stage,
            StartedAt = hasStartTime ? startedAt : null
        };
    }

    private async Task DeleteAsync(string id, string token, CancellationToken cancellationToken)
    {
        var deleteUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeDeleteUrl, id);

        await SendAsync(HttpMethod.Delete, deleteUrl, token, null, cancellationToken);
    }

    private async Task<YouTubeStream?> FindStreamAsync(string token, string title, CancellationToken cancellationToken)
    {
        var items = await ItemsAsync(AppConsts.YouTubeOwnStreamsUrl, token, cancellationToken);

        return items
            .Select(YouTubeStream.From)
            .FirstOrDefault(stream => stream.Title == title);
    }

    private async Task<List<JsonNode>> ItemsAsync(string url, string token, CancellationToken cancellationToken)
    {
        var answer = await SendAsync(HttpMethod.Get, url, token, null, cancellationToken);
        var items = answer["items"]?.AsArray() ?? [];

        return items
            .OfType<JsonNode>()
            .ToList();
    }

    private async Task<YouTubeStream> CreateStreamAsync(string token, string title, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["snippet"] = new JsonObject
            {
                ["title"] = title
            },
            ["cdn"] = new JsonObject
            {
                ["ingestionType"] = AppConsts.YouTubeIngestionType,
                ["frameRate"] = AppConsts.YouTubeVariable,
                ["resolution"] = AppConsts.YouTubeVariable
            },
            ["contentDetails"] = new JsonObject
            {
                ["isReusable"] = true
            }
        };

        var answer = await SendAsync(HttpMethod.Post, AppConsts.YouTubeStreamsUrl, token, body, cancellationToken);

        return YouTubeStream.From(answer);
    }

    private async Task<string> CreateBroadcastAsync(string token, BroadcastPrivacy privacy, BroadcastDescription description, DateTimeOffset scheduledAt, CancellationToken cancellationToken)
    {
        var status = privacy.ToString();

        var body = new JsonObject
        {
            ["snippet"] = Snippet(description, scheduledAt),
            ["status"] = new JsonObject
            {
                ["privacyStatus"] = status.ToLowerInvariant(),
                ["selfDeclaredMadeForKids"] = false
            },
            ["contentDetails"] = new JsonObject
            {
                ["enableAutoStart"] = true,
                ["enableAutoStop"] = true,
                ["enableDvr"] = true,
                ["latencyPreference"] = AppConsts.YouTubeLatency
            }
        };

        var answer = await SendAsync(HttpMethod.Post, AppConsts.YouTubeBroadcastsUrl, token, body, cancellationToken);
        var id = answer["id"] ?? throw new HttpRequestException("YouTube sent a broadcast without its identifier.");

        return id.GetValue<string>();
    }

    private static JsonObject Snippet(BroadcastDescription description, DateTimeOffset scheduledAt)
    {
        return new JsonObject
        {
            ["title"] = description.Title,
            ["description"] = description.Text,
            ["scheduledStartTime"] = scheduledAt.ToString(AppConsts.YouTubeDateFormat, CultureInfo.InvariantCulture)
        };
    }

    private async Task<JsonNode> SendAsync(HttpMethod method, string url, string token, JsonObject? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue(AppConsts.YouTubeBearerScheme, token);

        if (body is not null)
            request.Content = JsonContent.Create(body);

        // Whoever calls this service handles one kind of failure: a late or unreadable answer fails as a refused one does.
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);

            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"YouTube answered {(int)response.StatusCode}: {text}");

            // YouTube answers a broadcast it deleted with no content at all.
            if (response.StatusCode == HttpStatusCode.NoContent)
                return new JsonObject();

            return JsonNode.Parse(text) ?? throw new HttpRequestException("YouTube sent an empty answer.");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HttpRequestException("YouTube took too long to answer.", exception);
        }
        catch (JsonException exception)
        {
            throw new HttpRequestException("YouTube sent an answer that could not be read.", exception);
        }
    }
}
