using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud;

namespace L4D2MatchStream.Tests.Fakes;

public class FakeBroadcastHud : IBroadcastHud
{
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
