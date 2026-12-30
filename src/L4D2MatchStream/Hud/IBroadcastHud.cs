using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Hud;

public interface IBroadcastHud
{
    void SetCampaign(string? campaign);

    bool Start(VideoFormat video);

    void Refresh();

    void Stop();
}
