using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeBroadcastHud : IBroadcastHud
{
    public string? Campaign { get; private set; }

    public void SetCampaign(string? campaign)
    {
        Campaign = campaign;
    }

    public bool Start(VideoFormat video)
    {
        return true;
    }

    public void Refresh()
    {
    }

    public void Stop()
    {
    }
}
