using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Broadcasts;

public class YouTubeBroadcastService(HttpClient http, BroadcastSettings settings, TimeProvider time) : IBroadcastService
{
    public async Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken)
    {
        var token = await TokenAsync(cancellationToken);
        var stream = await FindStreamAsync(token, cancellationToken) ?? await CreateStreamAsync(token, cancellationToken);
        var scheduledAt = time.GetUtcNow();
        var id = await CreateBroadcastAsync(token, description, scheduledAt, cancellationToken);
        var bindUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeBindUrl, id, stream.Id);

        await SendAsync(HttpMethod.Post, bindUrl, token, null, cancellationToken);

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
            ["snippet"] = new JsonObject
            {
                ["title"] = description.Title,
                ["description"] = description.Text,
                ["scheduledStartTime"] = scheduledAt.ToString("O", CultureInfo.InvariantCulture)
            }
        };

        await SendAsync(HttpMethod.Put, AppConsts.YouTubeSnippetUrl, token, body, cancellationToken);
    }

    public async Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        if (broadcast.Id is null)
            return;

        var token = await TokenAsync(cancellationToken);
        var completeUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeCompleteUrl, broadcast.Id);

        await SendAsync(HttpMethod.Post, completeUrl, token, null, cancellationToken);
    }

    private async Task<string> TokenAsync(CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["client_id"] = settings.YouTube.ClientId,
            ["client_secret"] = settings.YouTube.ClientSecret,
            ["refresh_token"] = settings.YouTube.RefreshToken,
            ["grant_type"] = AppConsts.YouTubeRefreshGrant
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, AppConsts.YouTubeTokenUrl);
        request.Content = new FormUrlEncodedContent(form);

        var answer = await SendAsync(request, cancellationToken);
        var token = answer["access_token"] ?? throw new JsonException("YouTube sent no access token.");

        return token.GetValue<string>();
    }

    private async Task<YouTubeStream?> FindStreamAsync(string token, CancellationToken cancellationToken)
    {
        var answer = await SendAsync(HttpMethod.Get, AppConsts.YouTubeOwnStreamsUrl, token, null, cancellationToken);
        var items = answer["items"]?.AsArray() ?? [];

        return items
            .OfType<JsonNode>()
            .Select(YouTubeStream.From)
            .FirstOrDefault(stream => stream.Title == settings.YouTube.StreamTitle);
    }

    private async Task<YouTubeStream> CreateStreamAsync(string token, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["snippet"] = new JsonObject
            {
                ["title"] = settings.YouTube.StreamTitle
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

    private async Task<string> CreateBroadcastAsync(string token, BroadcastDescription description, DateTimeOffset scheduledAt, CancellationToken cancellationToken)
    {
        var privacy = settings.YouTube.Privacy.ToString();

        var body = new JsonObject
        {
            ["snippet"] = new JsonObject
            {
                ["title"] = description.Title,
                ["description"] = description.Text,
                ["scheduledStartTime"] = scheduledAt.ToString("O", CultureInfo.InvariantCulture)
            },
            ["status"] = new JsonObject
            {
                ["privacyStatus"] = privacy.ToLowerInvariant(),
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
        var id = answer["id"] ?? throw new JsonException("YouTube sent a broadcast without its identifier.");

        return id.GetValue<string>();
    }

    private async Task<JsonNode> SendAsync(HttpMethod method, string url, string token, JsonObject? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue(AppConsts.YouTubeBearerScheme, token);

        if (body is not null)
            request.Content = JsonContent.Create(body);

        return await SendAsync(request, cancellationToken);
    }

    private async Task<JsonNode> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await http.SendAsync(request, cancellationToken);

        var text = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"YouTube answered {(int)response.StatusCode}: {text}");

        return JsonNode.Parse(text) ?? throw new JsonException("YouTube sent an empty answer.");
    }
}
