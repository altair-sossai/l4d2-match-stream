using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Capture;

public class SegmentDirectory(CaptureSettings settings)
{
    private int run;

    public void Clear()
    {
        Directory.CreateDirectory(settings.Directory);

        foreach (var file in Files())
            File.Delete(file);
    }

    public string NextPattern()
    {
        run++;

        var name = run.ToString(AppConsts.RunFormat) + AppConsts.SegmentNumberPattern;

        return Path.Combine(settings.Directory, name);
    }

    public IReadOnlyList<string> Files()
    {
        var files = Directory.GetFiles(settings.Directory, AppConsts.SegmentSearchPattern);

        Array.Sort(files, StringComparer.Ordinal);

        return files;
    }

    public string Newest()
    {
        var files = Files();

        if (files.Count == 0)
            return string.Empty;

        return files[^1];
    }
}
