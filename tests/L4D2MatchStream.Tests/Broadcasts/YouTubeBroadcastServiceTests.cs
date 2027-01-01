using System.Net;
using System.Text.Json.Nodes;
using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace L4D2MatchStream.Tests.Broadcasts;

[TestClass]
public class YouTubeBroadcastServiceTests
{
    private const string NoStreams = """{ "items": [] }""";
    private const string Bound = """{ "id": "broadcast-1" }""";
    private const string Allowed = """{ "id": "broadcast-1", "status": { "privacyStatus": "unlisted", "embeddable": true } }""";

    private const string Stream = """
        {
          "id": "stream-1",
          "snippet": { "title": "competitive-1" },
          "cdn": { "ingestionInfo": { "streamName": "key-1", "ingestionAddress": "rtmp://a.rtmp.youtube.com/live2", "rtmpsIngestionAddress": "rtmps://a.rtmps.youtube.com/live2" } }
        }
        """;

    private const string OtherStream = """
        {
          "id": "stream-0",
          "snippet": { "title": "competitive-2" },
          "cdn": { "ingestionInfo": { "streamName": "key-0", "ingestionAddress": "rtmp://a.rtmp.youtube.com/live2" } }
        }
        """;

    private static readonly BroadcastPlan Plan = Plans.Of(Plans.Title, BroadcastPrivacy.Unlisted, 60);

    private static readonly BroadcastDescription Description = new()
    {
        Title = "Dark Carnival 812 x 640 | Competitive 1",
        Text = "Competitive 1\nhttps://stats.example.com/servers/competitive-1"
    };

    private static readonly Broadcast OnYouTube = new()
    {
        Id = "broadcast-1",
        IngestUrl = "rtmps://a.rtmps.youtube.com/live2/key-1"
    };

    private readonly FakeHttpHandler handler = new();
    private readonly FakeLogger<YouTubeBroadcastService> logger = new();

    private readonly FakeHubClient hub = new()
    {
        Token = new YouTubeToken
        {
            AccessToken = "token-1"
        }
    };

    [TestMethod]
    public async Task TheBroadcastUsesTheStreamOfTheChannelNamedAfterTheServer()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{OtherStream}}, {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        var broadcast = await Service().StartAsync(Plan, Description, CancellationToken.None);

        Assert.AreEqual("broadcast-1", broadcast.Id);
        Assert.AreEqual("rtmps://a.rtmps.youtube.com/live2/key-1", broadcast.IngestUrl);
        Assert.HasCount(3, handler.Requests);
        Assert.Contains("liveBroadcasts/bind", handler.Requests[2].Url);
        Assert.Contains("id=broadcast-1", handler.Requests[2].Url);
        Assert.Contains("streamId=stream-1", handler.Requests[2].Url);
    }

    [TestMethod]
    public async Task AStreamNamedAfterTheServerIsCreatedWhenTheChannelHasNone()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{OtherStream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Stream);
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        var broadcast = await Service().StartAsync(Plan, Description, CancellationToken.None);

        var created = JsonNode.Parse(handler.Requests[1].Body)!;

        Assert.AreEqual(HttpMethod.Post, handler.Requests[1].Method);
        Assert.AreEqual(Plans.Server, created["snippet"]!["title"]!.GetValue<string>());
        Assert.IsTrue(created["contentDetails"]!["isReusable"]!.GetValue<bool>());
        Assert.AreEqual("rtmps://a.rtmps.youtube.com/live2/key-1", broadcast.IngestUrl);
    }

    [TestMethod]
    public async Task TheVideoOfTheBroadcastIsAllowedOnOtherSitesWithWhatTheChannelChoseForIt()
    {
        handler.Answer(HttpStatusCode.OK, """{ "items": [ { "id": "broadcast-1", "status": { "uploadStatus": "uploaded", "privacyStatus": "unlisted", "license": "creativeCommon", "embeddable": false, "publicStatsViewable": false, "madeForKids": false } } ] }""");
        handler.Answer(HttpStatusCode.OK, Allowed);

        await Service().AllowOnOtherSitesAsync(OnYouTube, CancellationToken.None);

        var wish = JsonNode.Parse(handler.Requests[1].Body)!;
        var status = wish["status"]!.AsObject();

        Assert.AreEqual(HttpMethod.Get, handler.Requests[0].Method);
        Assert.AreEqual("https://www.googleapis.com/youtube/v3/videos?part=id,status&id=broadcast-1", handler.Requests[0].Url);
        Assert.AreEqual(HttpMethod.Put, handler.Requests[1].Method);
        Assert.AreEqual("https://www.googleapis.com/youtube/v3/videos?part=id,status", handler.Requests[1].Url);
        Assert.AreEqual("broadcast-1", wish["id"]!.GetValue<string>());
        Assert.IsTrue(status["embeddable"]!.GetValue<bool>());
        Assert.AreEqual("unlisted", status["privacyStatus"]!.GetValue<string>());
        Assert.AreEqual("creativeCommon", status["license"]!.GetValue<string>());
        Assert.IsFalse(status["publicStatsViewable"]!.GetValue<bool>());
        Assert.IsFalse(status["selfDeclaredMadeForKids"]!.GetValue<bool>());
        Assert.HasCount(5, status);
    }

    [TestMethod]
    public async Task AnAnswerThatLeavesTheVideoOffOtherSitesIsARefusal()
    {
        handler.Answer(HttpStatusCode.OK, """{ "items": [ { "id": "broadcast-1", "status": { "privacyStatus": "public", "embeddable": false } } ] }""");
        handler.Answer(HttpStatusCode.OK, """{ "id": "broadcast-1", "status": { "privacyStatus": "public", "embeddable": false } }""");

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().AllowOnOtherSitesAsync(OnYouTube, CancellationToken.None));

        Assert.Contains("without allowing", exception.Message);
    }

    [TestMethod]
    public async Task AVideoWithoutItsPrivacyIsNotChanged()
    {
        handler.Answer(HttpStatusCode.OK, """{ "items": [ { "id": "broadcast-1" } ] }""");

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().AllowOnOtherSitesAsync(OnYouTube, CancellationToken.None));

        Assert.Contains("without its privacy", exception.Message);
        Assert.HasCount(1, handler.Requests);
    }

    [TestMethod]
    public async Task AVideoYouTubeDoesNotKnowIsNotChanged()
    {
        handler.Answer(HttpStatusCode.OK, NoStreams);

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().AllowOnOtherSitesAsync(OnYouTube, CancellationToken.None));

        Assert.Contains("does not know the video", exception.Message);
        Assert.HasCount(1, handler.Requests);
    }

    [TestMethod]
    public async Task TheBroadcastIsCreatedWithoutAskingForEmbedding()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Plan, Description, CancellationToken.None);

        var created = JsonNode.Parse(handler.Requests[1].Body)!;

        Assert.HasCount(3, handler.Requests);
        Assert.IsNull(created["contentDetails"]!["enableEmbed"]);
    }

    [TestMethod]
    public async Task TheBroadcastStartsAndStopsByItselfWithNormalLatencyAndThePrivacyOfThePlan()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Plan, Description, CancellationToken.None);

        var created = JsonNode.Parse(handler.Requests[1].Body)!;

        Assert.AreEqual(Description.Title, created["snippet"]!["title"]!.GetValue<string>());
        Assert.AreEqual("2026-12-23T20:00:00.0000000+00:00", created["snippet"]!["scheduledStartTime"]!.GetValue<string>());
        Assert.AreEqual("unlisted", created["status"]!["privacyStatus"]!.GetValue<string>());
        Assert.IsTrue(created["contentDetails"]!["enableAutoStart"]!.GetValue<bool>());
        Assert.IsTrue(created["contentDetails"]!["enableAutoStop"]!.GetValue<bool>());
        Assert.AreEqual("normal", created["contentDetails"]!["latencyPreference"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task EveryCallCarriesTheAccessTokenOfTheSite()
    {
        handler.Answer(HttpStatusCode.OK, NoStreams);
        handler.Answer(HttpStatusCode.OK, Stream);
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Plan, Description, CancellationToken.None);

        Assert.AreEqual(1, hub.TokenReads);
        Assert.HasCount(4, handler.Requests);
        Assert.IsTrue(handler.Requests.All(request => request.Authorization == "Bearer token-1"));
        Assert.IsTrue(handler.Requests.All(request => request.Url.StartsWith("https://www.googleapis.com/youtube/v3/")));
    }

    [TestMethod]
    public async Task WithoutTheAccessOfTheSiteNothingIsAskedOfYouTube()
    {
        hub.Token = null;

        var broadcast = new Broadcast
        {
            Id = "broadcast-1",
            ScheduledAt = Clock.Start,
            IngestUrl = "rtmps://a.rtmps.youtube.com/live2/key-1"
        };

        var starting = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Plan, Description, CancellationToken.None));

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().UpdateAsync(broadcast, Description, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().EndAsync(broadcast, CancellationToken.None));

        Assert.AreEqual("The site gave no access to YouTube.", starting.Message);
        Assert.IsEmpty(handler.Requests);
    }

    [TestMethod]
    public async Task TheBroadcastIsCreatedWithItsTitleAndItsDescription()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        await Service().StartAsync(Plan, Description, CancellationToken.None);

        var snippet = JsonNode.Parse(handler.Requests[1].Body)?["snippet"];

        Assert.AreEqual(Description.Title, snippet?["title"]?.GetValue<string>());
        Assert.AreEqual(Description.Text, snippet?["description"]?.GetValue<string>());
    }

    [TestMethod]
    public async Task TheTitleAndTheDescriptionAreChangedOnTheBroadcastThatIsOnAir()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.OK, Bound);

        var service = Service();
        var broadcast = await service.StartAsync(Plan, Description, CancellationToken.None);

        await service.UpdateAsync(broadcast, Description, CancellationToken.None);

        var update = handler.Requests[3];
        var body = JsonNode.Parse(update.Body);
        var snippet = body?["snippet"];

        Assert.AreEqual(2, hub.TokenReads);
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
            IngestUrl = FakeBroadcastService.IngestUrl
        };

        await Service().UpdateAsync(broadcast, Description, CancellationToken.None);

        Assert.AreEqual(0, hub.TokenReads);
        Assert.IsEmpty(handler.Requests);
    }

    [TestMethod]
    [DataRow("live", true)]
    [DataRow("liveStarting", false)]
    [DataRow("ready", false)]
    [DataRow("complete", false)]
    public async Task ABroadcastIsLiveOnlyWhenYouTubePlaysIt(string status, bool expected)
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ { "id": "broadcast-1", "status": { "lifeCycleStatus": "{{status}}" } } ] }""");

        var live = await Service().LiveStatusAsync(OnYouTube, CancellationToken.None);
        var request = handler.Requests.Single();

        Assert.AreEqual(expected, live.IsLive);
        Assert.AreEqual(HttpMethod.Get, request.Method);
        Assert.AreEqual("Bearer token-1", request.Authorization);
        Assert.Contains("liveBroadcasts?part=id,snippet,status", request.Url);
        Assert.Contains("id=broadcast-1", request.Url);
    }

    [TestMethod]
    public async Task YouTubeSaysWhenTheVideoStarted()
    {
        handler.Answer(HttpStatusCode.OK, """{ "items": [ { "id": "broadcast-1", "snippet": { "actualStartTime": "2026-12-23T20:01:12Z" }, "status": { "lifeCycleStatus": "live" } } ] }""");

        var live = await Service().LiveStatusAsync(OnYouTube, CancellationToken.None);

        Assert.IsTrue(live.IsLive);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 23, 20, 1, 12, TimeSpan.Zero), live.StartedAt);
    }

    [TestMethod]
    public async Task ABroadcastYouTubeDoesNotKnowIsNotLive()
    {
        handler.Answer(HttpStatusCode.OK, NoStreams);

        var live = await Service().LiveStatusAsync(OnYouTube, CancellationToken.None);

        Assert.IsFalse(live.IsLive);
        Assert.IsNull(live.StartedAt);
    }

    [TestMethod]
    public async Task ABroadcastThatIsNotOfYouTubeIsNotAskedAbout()
    {
        var broadcast = new Broadcast
        {
            IngestUrl = "rtmp://ingest.example/live/key"
        };

        var live = await Service().LiveStatusAsync(broadcast, CancellationToken.None);

        Assert.IsFalse(live.IsLive);
        Assert.IsNull(live.StartedAt);
        Assert.IsEmpty(handler.Requests);
    }

    [TestMethod]
    public async Task EndingCompletesTheBroadcast()
    {
        handler.Answer(HttpStatusCode.OK, Bound);

        var broadcast = new Broadcast
        {
            Id = "broadcast-1",
            IngestUrl = "rtmps://a.rtmps.youtube.com/live2/key-1"
        };

        await Service().EndAsync(broadcast, CancellationToken.None);

        var request = handler.Requests.Single();

        Assert.AreEqual("Bearer token-1", request.Authorization);
        Assert.Contains("liveBroadcasts/transition", request.Url);
        Assert.Contains("broadcastStatus=complete", request.Url);
        Assert.Contains("id=broadcast-1", request.Url);
    }

    [TestMethod]
    public async Task ABroadcastThatCannotBeBoundToItsStreamIsRemoved()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.Forbidden, """{ "error": { "message": "The broadcast cannot be bound to the stream." } }""");
        handler.Answer(HttpStatusCode.NoContent, string.Empty);

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Plan, Description, CancellationToken.None));

        var request = handler.Requests[3];

        Assert.Contains("cannot be bound to the stream", exception.Message);
        Assert.HasCount(4, handler.Requests);
        Assert.AreEqual(HttpMethod.Delete, request.Method);
        Assert.AreEqual("Bearer token-1", request.Authorization);
        Assert.AreEqual("https://www.googleapis.com/youtube/v3/liveBroadcasts?id=broadcast-1", request.Url);
        Assert.Contains("was removed", logger.Lines.Single());
    }

    [TestMethod]
    public async Task ABroadcastThatCannotBeRemovedStillFailsWithWhatTheBindAnswered()
    {
        handler.Answer(HttpStatusCode.OK, $$"""{ "items": [ {{Stream}} ] }""");
        handler.Answer(HttpStatusCode.OK, Bound);
        handler.Answer(HttpStatusCode.Forbidden, """{ "error": { "message": "The broadcast cannot be bound to the stream." } }""");
        handler.Answer(HttpStatusCode.ServiceUnavailable, """{ "error": { "message": "Backend error." } }""");

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Plan, Description, CancellationToken.None));

        var line = logger.Lines.Single();

        Assert.Contains("cannot be bound to the stream", exception.Message);
        Assert.HasCount(4, handler.Requests);
        Assert.Contains("stays on the channel", line);
        Assert.Contains("Backend error", line);
    }

    [TestMethod]
    public async Task AnErrorSaysWhatYouTubeAnswered()
    {
        handler.Answer(HttpStatusCode.Forbidden, """{ "error": { "message": "The user is not enabled for live streaming." } }""");

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Plan, Description, CancellationToken.None));

        Assert.Contains("403", exception.Message);
        Assert.Contains("not enabled for live streaming", exception.Message);
    }

    [TestMethod]
    public async Task AnAnswerThatTakesTooLongFailsAsARefusedOne()
    {
        handler.TimesOut = true;

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Plan, Description, CancellationToken.None));

        Assert.Contains("too long", exception.Message);
    }

    [TestMethod]
    public async Task ARequestCancelledByTheProgramStaysACancellation()
    {
        using var cancellation = new CancellationTokenSource();

        handler.TimesOut = true;

        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Service().StartAsync(Plan, Description, cancellation.Token));
    }

    [TestMethod]
    public async Task AnAnswerThatCannotBeReadFailsAsARefusedOne()
    {
        handler.Answer(HttpStatusCode.OK, "<html>");

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => Service().StartAsync(Plan, Description, CancellationToken.None));

        Assert.Contains("could not be read", exception.Message);
    }

    private YouTubeBroadcastService Service()
    {
        var http = new HttpClient(handler);
        var time = new FakeTimeProvider(Clock.Start);

        return new YouTubeBroadcastService(http, hub, time, logger);
    }
}
