using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Tests.Settings;

[TestClass]
public class HubSettingsTests
{
    [TestMethod]
    [DataRow("https://stats.example.com", true)]
    [DataRow("https://stats.example.com/", true)]
    [DataRow("http://stats.example.com", false)]
    [DataRow("http://localhost:5211", true)]
    [DataRow("http://127.0.0.1:5211", true)]
    [DataRow("ftp://localhost", false)]
    [DataRow("stats.example.com", false)]
    [DataRow("", false)]
    public void TheKeyOnlyGoesToAnAddressThatHidesIt(string url, bool expected)
    {
        var settings = new HubSettings
        {
            Url = url
        };

        Assert.AreEqual(expected, settings.ProtectsTheKey());
    }
}
