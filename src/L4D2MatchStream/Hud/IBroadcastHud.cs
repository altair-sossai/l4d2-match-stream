using L4D2MatchStream.Capture;

namespace L4D2MatchStream.Hud;

public interface IBroadcastHud
{
    bool Start(VideoFormat video);

    void Refresh();

    void Stop();
}
