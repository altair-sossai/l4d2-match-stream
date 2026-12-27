namespace L4D2MatchStream.Settings;

public class AddonSettings
{
    public string Directory { get; init; } = string.Empty;

    public string[] Workshop { get; init; } = [];

    public string FontsDirectory { get; init; } = string.Empty;

    public string[] Fonts { get; init; } = [];

    public int ChatFontPercent { get; init; } = AppConsts.ChatFontGamePercent;
}
