using System.Globalization;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Hud.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Hud;

public class BroadcastHud(HudSettings settings, HudPainter painter, TimeProvider time, ILogger<BroadcastHud> logger) : IBroadcastHud
{
    private readonly Lock access = new();
    private readonly GameLog log = new(settings);
    private readonly HudReader reader = new();
    private readonly HudClock clock = new();

    private HudFrame? frame;
    private HudState? state;
    private DateTimeOffset stateReadAt;
    private string drawn = string.Empty;
    private bool isFailing;

    public bool Start(VideoFormat video)
    {
        if (!settings.Enabled)
            return false;

        lock (access)
        {
            try
            {
                frame = new HudFrame(video);
                state = null;
                isFailing = false;

                log.SkipToEnd();
                reader.Forget();
                Draw(frame);

                return true;
            }
            catch (Exception exception)
            {
                // A match without the HUD is better than no broadcast of it.
                logger.LogWarning(exception, "The HUD could not be drawn: the broadcast goes without it.");

                frame = null;

                return false;
            }
        }
    }

    public void Refresh()
    {
        lock (access)
        {
            if (frame is null)
                return;

            try
            {
                Read();
                Draw(frame);

                isFailing = false;
            }
            catch (Exception exception)
            {
                if (!isFailing)
                    logger.LogWarning(exception, "The HUD could not be drawn: the broadcast keeps the last one.");

                isFailing = true;
            }
        }
    }

    public void Stop()
    {
        lock (access)
            frame = null;
    }

    private void Read()
    {
        var now = time.GetUtcNow();

        foreach (var line in log.ReadLines())
        {
            var read = reader.Read(line);

            if (read is null)
                continue;

            state = read;
            stateReadAt = now;

            clock.Follow(read, now);
        }

        // A map that loads, or a server without the plugin: old numbers would pass for the ones of now.
        if (now - stateReadAt > AppConsts.HudStateLifetime)
            state = null;
    }

    private void Draw(HudFrame current)
    {
        var shown = state is null ? null : clock.Advance(state, time.GetUtcNow());
        var times = shown?.InfectedRows.Select(infected => string.Create(CultureInfo.InvariantCulture, $"{infected.Status} {infected.RechargeShare}")) ?? [];
        var content = $"{current.Width}x{current.Height}{AppConsts.LineEnd}{state?.Source}{string.Join(AppConsts.LineEnd, times)}";

        if (content == drawn && File.Exists(settings.Image))
            return;

        var image = painter.Paint(shown, current);
        var partial = settings.Image + AppConsts.PartialExtension;

        // The capture reads the file many times a second and must always find a whole one.
        File.WriteAllBytes(partial, image);
        File.Move(partial, settings.Image, true);

        drawn = content;
    }
}
