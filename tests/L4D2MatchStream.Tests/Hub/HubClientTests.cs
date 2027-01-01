using System.Net;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Hub;

[TestClass]
public class HubClientTests
{
    private const string Key = "competitive-1:secret-1";

    private static readonly OnAirReport OnAir = new()
    {
        VideoId = "video-1",
        CapturedAt = Clock.Start,
        PositionInSeconds = -12.5
    };

    private const string Plan = """
        { "server": "competitive-1", "enabled": true, "title": "{campaign} {score} | {server}", "privacy": "Unlisted", "minimumPlayers": 4, "startAfterSeconds": 45, "stopAfterSeconds": 240, "delayInSeconds": 120, "maximumPerMatch": 5 }
        """;

    private const string PlanWithPicture = """
        { "server": "competitive-1", "enabled": true, "title": "{campaign} {score} | {server}", "privacy": "Public", "minimumPlayers": 4, "startAfterSeconds": 30, "stopAfterSeconds": 300, "delayInSeconds": 60, "videoWidth": 1920, "videoHeight": 1080, "framesPerSecond": 60, "videoBitrateInKbps": 12000 }
        """;

    private const string Live = """
        {
          "server": { "publicId": "competitive-1", "name": "Competitive 1", "address": "203.0.113.10:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "configuration": "ZoneMod v2.9.2b", "maxPlayers": 30, "players": 3 },
          "round": { "isInReady": false, "isInPause": false, "inSecondHalf": false, "maxChapterProgressPoints": 500, "tankPercent": 0.4, "witchPercent": 0.7 },
          "survivors": [
            { "communityId": "76561198000000001", "name": "One", "isBot": false, "isAdmin": false, "character": "Nick", "isAlive": true, "health": 100, "maxHealth": 100, "progress": 0.2 },
            { "name": "Rochelle", "isBot": true, "isAdmin": false, "character": "Rochelle", "isAlive": true, "health": 100, "maxHealth": 100, "progress": 0.2 }
          ],
          "infected": [
            { "communityId": "76561198000000002", "name": "Two", "isBot": false, "isAdmin": false },
            { "communityId": "76561198000000003", "name": "Three", "isBot": false, "isAdmin": true }
          ],
          "spectators": [
            { "communityId": "76561198000000004", "name": "Stream", "isBot": false, "isAdmin": false }
          ]
        }
        """;

    private const string Page = """
        {
          "items": [
            { "id": 1532, "server": { "publicId": "competitive-1", "name": "Competitive 1" }, "seasonId": 12, "campaign": "Dark Carnival", "competitive": true, "teamSize": 4, "mapCount": 3, "startedAt": "2026-12-23T22:00:00Z", "lastMapAt": "2026-12-23T22:40:00Z", "teams": [], "winner": "A", "url": "/matches/1532" },
            { "id": 1531, "server": { "publicId": "competitive-1", "name": "Competitive 1" }, "seasonId": 12, "competitive": true, "teamSize": 4, "mapCount": 5, "startedAt": "2026-12-23T20:00:00Z", "endedAt": "2026-12-23T21:50:00Z", "lastMapAt": "2026-12-23T21:50:00Z", "teams": [], "url": "/matches/1531" }
          ],
          "page": 1, "pageSize": 25, "total": 2, "totalPages": 1
        }
        """;

    private const string Match = """
        {
          "id": 1532, "server": { "publicId": "competitive-1", "name": "Competitive 1" }, "seasonId": 12, "campaign": "Dark Carnival", "competitive": true, "teamSize": 4, "mapCount": 3,
          "startedAt": "2026-12-23T22:00:00Z", "lastMapAt": "2026-12-23T22:40:00Z", "winner": "A", "url": "/matches/1532",
          "teams": [
            { "code": "A", "score": 2850, "totals": { "siDamage": 5000 }, "players": [
              { "player": { "communityId": "76561198000000001", "name": "One" }, "statistics": { "mvpSiDamage": 1, "mvpCommon": 1, "siDamage": 2400 } },
              { "player": { "communityId": "76561198000000002", "name": "Two" }, "statistics": { "mvpSiDamage": 0, "mvpCommon": 0, "siDamage": 2600 } } ] },
            { "code": "B", "score": 2400, "totals": { "siDamage": 4000 }, "players": [
              { "player": { "communityId": "76561198000000003", "name": "Three" }, "statistics": { "mvpSiDamage": 2, "mvpCommon": 1, "siDamage": 3000 } } ] }
          ],
          "maps": [ { "fileId": 8841, "number": 1, "mapName": "c2m1_highway", "teamAScore": 600, "teamBScore": 500, "url": "/matches/1532/statistics/8841" } ]
        }
        """;

    private readonly FakeHttpHandler handler = new();

    [TestMethod]
    public async Task TheLiveServerOfTheSiteIsRead()
    {
        handler.Answer(HttpStatusCode.OK, Live);

        var live = await Client().LiveAsync(Plans.Server, CancellationToken.None);

        Assert.IsNotNull(live);
        Assert.AreEqual("Competitive 1", live.Server.Name);
        Assert.AreEqual("203.0.113.10:27015", live.Server.Address);
        Assert.AreEqual(ServerState.Online, live.Server.State);
        Assert.AreEqual("Dark Carnival", live.Server.Campaign);
        Assert.AreEqual("ZoneMod v2.9.2b", live.Server.Configuration);
        Assert.AreEqual(3, live.HumanPlayers());
        Assert.AreEqual("https://stats.example.com/api/v1/servers/competitive-1", handler.Requests.Single().Url);
    }

    [TestMethod]
    public async Task AServerTheSiteDoesNotKnowIsNoServer()
    {
        handler.Answer(HttpStatusCode.NotFound, """{ "status": 404 }""");

        var live = await Client().LiveAsync(Plans.Server, CancellationToken.None);

        Assert.IsNull(live);
    }

    [TestMethod]
    public async Task ThePlanOfTheBroadcastIsAskedWithTheKeyAndReadWhole()
    {
        handler.Answer(HttpStatusCode.OK, Plan);

        var plan = await Client().PlanAsync(CancellationToken.None);
        var request = handler.Requests.Single();

        Assert.IsNotNull(plan);
        Assert.AreEqual(Plans.Server, plan.Server);
        Assert.IsTrue(plan.Enabled);
        Assert.AreEqual("{campaign} {score} | {server}", plan.Title);
        Assert.AreEqual(BroadcastPrivacy.Unlisted, plan.Privacy);
        Assert.AreEqual(4, plan.MinimumPlayers);
        Assert.AreEqual(45, plan.StartAfterSeconds);
        Assert.AreEqual(240, plan.StopAfterSeconds);
        Assert.AreEqual(120, plan.DelayInSeconds);
        Assert.AreEqual(5, plan.MaximumPerMatch);
        Assert.AreEqual(HttpMethod.Get, request.Method);
        Assert.AreEqual("https://stats.example.com/api/broadcast/settings", request.Url);
        Assert.AreEqual(Key, request.Authorization);
    }

    [TestMethod]
    public async Task ThePictureOfThePlanIsRead()
    {
        handler.Answer(HttpStatusCode.OK, PlanWithPicture);

        var plan = await Client().PlanAsync(CancellationToken.None);

        Assert.IsNotNull(plan);
        Assert.AreEqual(1920, plan.VideoWidth);
        Assert.AreEqual(1080, plan.VideoHeight);
        Assert.AreEqual(60, plan.FramesPerSecond);
        Assert.AreEqual(12000, plan.VideoBitrateInKbps);
    }

    [TestMethod]
    public async Task APlanOfASiteThatDoesNotChooseThePictureHasNone()
    {
        handler.Answer(HttpStatusCode.OK, Plan);

        var plan = await Client().PlanAsync(CancellationToken.None);

        Assert.IsNotNull(plan);
        Assert.IsNull(plan.VideoWidth);
        Assert.IsNull(plan.VideoHeight);
        Assert.IsNull(plan.FramesPerSecond);
        Assert.IsNull(plan.VideoBitrateInKbps);
    }

    [TestMethod]
    public async Task AKeyTheSiteRefusesIsNoPlan()
    {
        handler.Answer(HttpStatusCode.Unauthorized, """{ "error": "The key is not valid." }""");

        var plan = await Client().PlanAsync(CancellationToken.None);

        Assert.IsNull(plan);
    }

    [TestMethod]
    public async Task APlanWithoutAllItsFieldsIsNoPlan()
    {
        handler.Answer(HttpStatusCode.OK, """{ "server": "competitive-1", "enabled": true }""");

        var plan = await Client().PlanAsync(CancellationToken.None);

        Assert.IsNull(plan);
    }

    [TestMethod]
    public async Task ASiteThatCannotBeReachedIsNoPlan()
    {
        var plan = await Client().PlanAsync(CancellationToken.None);

        Assert.IsNull(plan);
    }

    [TestMethod]
    public async Task TheAccessToYouTubeIsAskedWithTheKey()
    {
        handler.Answer(HttpStatusCode.OK, """{ "accessToken": "token-1", "expiresInSeconds": 3599 }""");

        var token = await Client().YouTubeTokenAsync(CancellationToken.None);
        var request = handler.Requests.Single();

        Assert.IsNotNull(token);
        Assert.AreEqual("token-1", token.AccessToken);
        Assert.AreEqual(HttpMethod.Post, request.Method);
        Assert.AreEqual("https://stats.example.com/api/broadcast/youtube-token", request.Url);
        Assert.AreEqual(Key, request.Authorization);
        Assert.AreEqual(string.Empty, request.Body);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Unauthorized)]
    [DataRow(HttpStatusCode.Conflict)]
    [DataRow(HttpStatusCode.BadGateway)]
    public async Task ASiteThatRefusesGivesNoAccessToYouTube(HttpStatusCode status)
    {
        handler.Answer(status, """{ "error": "The YouTube keys are not saved." }""");

        var token = await Client().YouTubeTokenAsync(CancellationToken.None);

        Assert.IsNull(token);
    }

    [TestMethod]
    public async Task WhatAnyoneCanReadIsAskedWithoutTheKey()
    {
        handler.Answer(HttpStatusCode.OK, Live);
        handler.Answer(HttpStatusCode.OK, Page);
        handler.Answer(HttpStatusCode.OK, Match);

        await Client().LiveAsync(Plans.Server, CancellationToken.None);
        await Client().MatchesAsync(Plans.Server, CancellationToken.None);
        await Client().MatchAsync(1532, CancellationToken.None);

        Assert.HasCount(3, handler.Requests);
        Assert.IsTrue(handler.Requests.All(request => request.Authorization is null));
    }

    [TestMethod]
    public async Task TheMatchesOfTheServerAreRead()
    {
        handler.Answer(HttpStatusCode.OK, Page);

        var matches = await Client().MatchesAsync(Plans.Server, CancellationToken.None);

        Assert.IsNotNull(matches);
        Assert.HasCount(2, matches);
        Assert.AreEqual(1532, matches[0].Id);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 23, 22, 40, 0, TimeSpan.Zero), matches[0].LastMapAt);
        Assert.AreEqual("https://stats.example.com/api/v1/matches?server=competitive-1", handler.Requests.Single().Url);
    }

    [TestMethod]
    public async Task AMatchIsReadWithItsTeamsItsScoreAndItsAwards()
    {
        handler.Answer(HttpStatusCode.OK, Match);

        var match = await Client().MatchAsync(1532, CancellationToken.None);

        Assert.IsNotNull(match);
        Assert.AreEqual("Dark Carnival | 2850 x 2400", match.Headline());
        Assert.AreEqual("One, Two", match.Teams[0].Names());
        Assert.AreEqual("Three", match.Mvp()?.Player.Name);
        Assert.AreEqual("/matches/1532", match.Url);
        Assert.AreEqual("https://stats.example.com/api/v1/matches/1532", handler.Requests.Single().Url);
    }

    [TestMethod]
    public async Task ASiteThatCannotBeReachedHasNoMatches()
    {
        var matches = await Client().MatchesAsync(Plans.Server, CancellationToken.None);
        var match = await Client().MatchAsync(1532, CancellationToken.None);

        Assert.IsNull(matches);
        Assert.IsNull(match);
    }

    [TestMethod]
    public async Task ASiteThatCannotBeReachedIsNoServer()
    {
        var live = await Client().LiveAsync(Plans.Server, CancellationToken.None);

        Assert.IsNull(live);
    }

    [TestMethod]
    public async Task AnAnswerThatIsNotTheLiveServerIsNoServer()
    {
        handler.Answer(HttpStatusCode.OK, "<html></html>");

        var live = await Client().LiveAsync(Plans.Server, CancellationToken.None);

        Assert.IsNull(live);
    }

    [TestMethod]
    public async Task TheVideoOnTheAirIsToldWithTheKey()
    {
        handler.Answer(HttpStatusCode.NoContent, string.Empty);

        await Client().OnAirAsync(OnAir, CancellationToken.None);

        var request = handler.Requests.Single();

        Assert.AreEqual(HttpMethod.Put, request.Method);
        Assert.AreEqual("https://stats.example.com/api/broadcast/on-air", request.Url);
        Assert.AreEqual(Key, request.Authorization);
        Assert.AreEqual("""{"videoId":"video-1","capturedAt":"2026-12-23T20:00:00+00:00","positionInSeconds":-12.5}""", request.Body);
    }

    [TestMethod]
    public async Task TheEndOfTheBroadcastIsToldWithTheKey()
    {
        handler.Answer(HttpStatusCode.NoContent, string.Empty);

        await Client().OffAirAsync(CancellationToken.None);

        var request = handler.Requests.Single();

        Assert.AreEqual(HttpMethod.Delete, request.Method);
        Assert.AreEqual("https://stats.example.com/api/broadcast/on-air", request.Url);
        Assert.AreEqual(Key, request.Authorization);
    }

    [TestMethod]
    public async Task ASiteThatCannotBeReachedDoesNotStopTheReportOfTheBroadcast()
    {
        await Client().OnAirAsync(OnAir, CancellationToken.None);
        await Client().OffAirAsync(CancellationToken.None);

        Assert.HasCount(2, handler.Requests);
    }

    private HubClient Client()
    {
        var settings = new HubSettings
        {
            Key = Key
        };

        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri(Plans.Site + "/")
        };

        return new HubClient(http, settings, NullLogger<HubClient>.Instance);
    }
}
