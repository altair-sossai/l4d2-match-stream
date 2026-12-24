using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Tests.Settings;

[TestClass]
public class HubSettingsTests
{
    [TestMethod]
    [DataRow("https://stats.example.com", false, true)]
    [DataRow("https://stats.example.com/", false, true)]
    [DataRow("http://stats.example.com", false, false)]
    [DataRow("http://stats.example.com", true, true)]
    [DataRow("http://localhost:5211", false, true)]
    [DataRow("http://127.0.0.1:5211", false, true)]
    [DataRow("stats.example.com", false, false)]
    [DataRow("", false, false)]
    public void TheKeyOnlyGoesToAnAddressThatHidesIt(string url, bool allowHttp, bool expected)
    {
        var settings = new HubSettings
        {
            Url = url,
            AllowHttp = allowHttp
        };

        Assert.AreEqual(expected, settings.ProtectsTheKey());
    }
}
