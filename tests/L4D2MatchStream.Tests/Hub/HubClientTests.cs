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
