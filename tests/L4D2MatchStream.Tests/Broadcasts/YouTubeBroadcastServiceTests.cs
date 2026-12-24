using System.Net;
using System.Text.Json.Nodes;
using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Broadcasts;

[TestClass]
public class YouTubeBroadcastServiceTests
{
    private const string Token = """{ "access_token": "token-1", "expires_in": 3599 }""";
    private const string NoStreams = """{ "items": [] }""";
    private const string Bound = """{ "id": "broadcast-1" }""";

    private const string Stream = """
        {
          "id": "stream-1",
          "snippet": { "title": "l4d2-match-stream" },
          "cdn": { "ingestionInfo": { "streamName": "key-1", "ingestionAddress": "rtmp://a.rtmp.youtube.com/live2", "rtmpsIngestionAddress": "rtmps://a.rtmps.youtube.com/live2" } }
        }
        """;

    private const string OtherStream = """
        {
          "id": "stream-0",
          "snippet": { "title": "Another stream" },
          "cdn": { "ingestionInfo": { "streamName": "key-0", "ingestionAddress": "rtmp://a.rtmp.youtube.com/live2" } }
        }
        """;

    private static readonly BroadcastDescription Description = new()
    {
        Title = "Dark Carnival 812 x 640 | Competitive 1",
        Text = "Competitive 1\nhttps://stats.example.com/servers/competitive-1"
    };

    private readonly FakeHttpHandler handler = new();

    [TestMethod]
    public async Task TheBroadcastUsesTheStreamOfTheChannelWithTheConfiguredTitle()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{OtherStream}}, {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        var broadcast = await Service().StartAsync(Description, CancellationToken.None);

        Assert.AreEqual("broadcast-1", broadcast.Id);
        Assert.AreEqual("rtmps://a.rtmps.youtube.com/live2/key-1", broadcast.IngestUrl);
        Assert.HasCount(4, handler.Requests);
        Assert.Contains("liveBroadcasts/bind", handler.Requests[3].Url);
        Assert.Contains("id=broadcast-1", handler.Requests[3].Url);
        Assert.Contains("streamId=stream-1", handler.Requests[3].Url);
    }

    [TestMethod]
    public async Task AStreamIsCreatedWhenTheChannelHasNone()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, NoStreams);
        handler.Answer(HttpStatusCode.OK, Stream);
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        var broadcast = await Service().StartAsync(Description, CancellationToken.None);

        var created = JsonNode.Parse(handler.Requests[2].Body)!;

        Assert.AreEqual(HttpMethod.Post, handler.Requests[2].Method);
        Assert.AreEqual("l4d2-match-stream", created["snippet"]!["title"]!.GetValue<string>());
        Assert.IsTrue(created["contentDetails"]!["isReusable"]!.GetValue<bool>());
        Assert.AreEqual("rtmps://a.rtmps.youtube.com/live2/key-1", broadcast.IngestUrl);
    }

    [TestMethod]
    public async Task TheBroadcastStartsAndStopsByItselfWithNormalLatency()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Description, CancellationToken.None);

        var created = JsonNode.Parse(handler.Requests[2].Body)!;

        Assert.AreEqual(Description.Title, created["snippet"]!["title"]!.GetValue<string>());
        Assert.AreEqual("2026-12-23T20:00:00.0000000+00:00", created["snippet"]!["scheduledStartTime"]!.GetValue<string>());
        Assert.AreEqual("unlisted", created["status"]!["privacyStatus"]!.GetValue<string>());
        Assert.IsTrue(created["contentDetails"]!["enableAutoStart"]!.GetValue<bool>());
        Assert.IsTrue(created["contentDetails"]!["enableAutoStop"]!.GetValue<bool>());
        Assert.AreEqual("normal", created["contentDetails"]!["latencyPreference"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task EveryCallCarriesTheAccessTokenOfTheRefreshToken()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Description, CancellationToken.None);

        Assert.Contains("refresh_token=refresh-1", handler.Requests[0].Body);
        Assert.Contains("client_id=client-1", handler.Requests[0].Body);
        Assert.IsNull(handler.Requests[0].Authorization);
        Assert.AreEqual("Bearer token-1", handler.Requests[1].Authorization);
        Assert.AreEqual("Bearer token-1", handler.Requests[3].Authorization);
    }

    [TestMethod]
    public async Task TheBroadcastIsCreatedWithItsTitleAndItsDescription()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Description, CancellationToken.None);

        var snippet = JsonNode.Parse(handler.Requests[2].Body)?["snippet"];

        Assert.AreEqual(Description.Title, snippet?["title"]?.GetValue<string>());
        Assert.AreEqual(Description.Text, snippet?["description"]?.GetValue<string>());
    }

    [TestMethod]
    public async Task TheTitleAndTheDescriptionAreChangedOnTheBroadcastThatIsOnAir()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, Bound);

        var service = Service();
        var broadcast = await service.StartAsync(Description, CancellationToken.None);

        await service.UpdateAsync(broadcast, Description, CancellationToken.None);

        var update = handler.Requests[5];
        var body = JsonNode.Parse(update.Body);
        var snippet = body?["snippet"];

        Assert.AreEqual(HttpMethod.Put, update.Method);
        Assert.Contains("liveBroadcasts?part=id,snippet", update.Url);
        Assert.AreEqual("Bearer token-1", update.Authorization);
        Assert.AreEqual("broadcast-1", body?["id"]?.GetValue<string>());
        Assert.AreEqual(Description.Title, snippet?["title"]?.GetValue<string>());
        Assert.AreEqual(Description.Text, snippet?["description"]?.GetValue<string>());
        Assert.AreEqual("2026-12-23T20:00:00.0000000+00:00", snippet?["scheduledStartTime"]?.GetValue<string>());
    }

    [TestMethod]
    public async Task ABroadcastThatIsNotOfYouTubeIsNotChanged()
    {
        var broadcast = new Broadcast
        {
            IngestUrl = "rtmp://ingest.example/live/key"
        };

        await Service().UpdateAsync(broadcast, Description, CancellationToken.None);

        Assert.IsEmpty(handler.Requests);
    }

    [TestMethod]
    public async Task EndingCompletesTheBroadcast()
    {
        handler.Answer(HttpStatusCode.OK, Token);
        handler.Answer(HttpStatusCode.OK, Bound);

        var broadcast = new Broadcast
        {
            Id = "broadcast-1",
            IngestUrl = "rtmps://a.rtmps.youtube.com/live2/key-1"
        };

        await Service().EndAsync(broadcast, CancellationToken.None);

        Assert.Contains("liveBroadcasts/transition", handler.Requests[1].Url);
        Assert.Contains("broadcastStatus=complete", handler.Requests[1].Url);
        Assert.Contains("id=broadcast-1", handler.Requests[1].Url);
    }

    [TestMethod]
    public async Task AnErrorSaysWhatYouTubeAnswered()
    {
        handler.Answer(HttpStatusCode.Forbidden, """{ "error": { "message": "The user is not enabled for live streaming." } }""");

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Description, CancellationToken.None));

        Assert.Contains("403", exception.Message);
        Assert.Contains("not enabled for live streaming", exception.Message);
    }

    private YouTubeBroadcastService Service()
    {
        var settings = new BroadcastSettings
        {
            Kind = BroadcastKind.YouTube,
            YouTube = new YouTubeSettings
            {
                ClientId = "client-1",
                ClientSecret = "secret-1",
                RefreshToken = "refresh-1",
                Privacy = BroadcastPrivacy.Unlisted
            }
        };

        var http = new HttpClient(handler);
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 23, 20, 0, 0, TimeSpan.Zero));

        return new YouTubeBroadcastService(http, settings, time);
    }
}
