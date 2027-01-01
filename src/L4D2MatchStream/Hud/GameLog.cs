using System.Text;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Hud;

public class GameLog(HudSettings settings)
{
    private long position;

    public void SkipToEnd()
    {
        var file = File.Exists(settings.GameLog) ? new FileInfo(settings.GameLog) : null;

        position = file?.Length ?? 0;
    }

    public IReadOnlyList<string> ReadLines()
    {
        if (!File.Exists(settings.GameLog))
        {
            position = 0;

            return [];
        }

        using var stream = new FileStream(settings.GameLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        // A game that starts again has a new file.
        if (stream.Length < position)
            position = 0;

        position = Math.Max(position, stream.Length - AppConsts.GameLogMaxRead);
        stream.Position = position;

        var content = new byte[stream.Length - position];
        var length = stream.ReadAtLeast(content, content.Length, false);
        var end = Array.LastIndexOf(content, (byte)AppConsts.LineEnd, Math.Max(length - 1, 0)) + 1;

        // What comes after the last end of line is still being written by the game.
        if (length == 0 || end == 0)
            return [];

        position += end;

        var text = Encoding.UTF8.GetString(content, 0, end);

        return [.. text.Split(AppConsts.LineEnd, StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd(AppConsts.LineReturn))];
    }
}
