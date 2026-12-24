using System.Net;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hub.Enums;
using L4D2MatchStream.Settings;
using L4D2MatchStream.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace L4D2MatchStream.Tests.Hub;

[TestClass]
public class HubClientTests
{
    private const string Live = """
        {
          "server": { "publicId": "competitive-1", "name": "Competitive 1", "address": "203.0.113.10:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "maxPlayers": 30, "players": 3 },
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

        var live = await Client().LiveAsync(CancellationToken.None);

        Assert.IsNotNull(live);
        Assert.AreEqual("Competitive 1", live.Server.Name);
        Assert.AreEqual("203.0.113.10:27015", live.Server.Address);
        Assert.AreEqual(ServerState.Online, live.Server.State);
        Assert.AreEqual("Dark Carnival", live.Server.Campaign);
        Assert.AreEqual(3, live.HumanPlayers());
        Assert.AreEqual("https://stats.example.com/api/v1/servers/competitive-1", handler.Requests.Single().Url);
    }

    [TestMethod]
    public async Task AServerTheSiteDoesNotKnowIsNoServer()
    {
        handler.Answer(HttpStatusCode.NotFound, """{ "status": 404 }""");

        var live = await Client().LiveAsync(CancellationToken.None);

        Assert.IsNull(live);
    }

    [TestMethod]
    public async Task TheDelayOfTheBroadcastIsReadWhenTheSiteHasOne()
    {
        handler.Answer(HttpStatusCode.OK, Live);
        handler.Answer(HttpStatusCode.OK, """{ "server": { "name": "Competitive 1", "state": "Online" }, "broadcast": { "delayInSeconds": 120 } }""");

        var without = await Client().LiveAsync(CancellationToken.None);
        var with = await Client().LiveAsync(CancellationToken.None);

        Assert.IsNull(without?.Broadcast);
        Assert.AreEqual(120, with?.Broadcast?.DelayInSeconds);
    }

    [TestMethod]
    public async Task TheMatchesOfTheServerAreRead()
    {
        handler.Answer(HttpStatusCode.OK, Page);

        var matches = await Client().MatchesAsync(CancellationToken.None);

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
        var matches = await Client().MatchesAsync(CancellationToken.None);
        var match = await Client().MatchAsync(1532, CancellationToken.None);

        Assert.IsNull(matches);
        Assert.IsNull(match);
    }

    [TestMethod]
    public async Task ASiteThatCannotBeReachedIsNoServer()
    {
        var live = await Client().LiveAsync(CancellationToken.None);

        Assert.IsNull(live);
    }

    [TestMethod]
    public async Task AnAnswerThatIsNotTheLiveServerIsNoServer()
    {
        handler.Answer(HttpStatusCode.OK, "<html></html>");

        var live = await Client().LiveAsync(CancellationToken.None);

        Assert.IsNull(live);
    }

    private HubClient Client()
    {
        var settings = new HubSettings
        {
            ServerPublicId = "competitive-1"
        };

        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://stats.example.com/")
        };

        return new HubClient(http, settings, NullLogger<HubClient>.Instance);
    }
}
