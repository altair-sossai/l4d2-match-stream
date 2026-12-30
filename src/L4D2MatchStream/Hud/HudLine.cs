using System.Globalization;

namespace L4D2MatchStream.Hud;

public class HudLine
{
    private readonly Dictionary<string, string> fields = [];

    public HudLine(string content)
    {
        // The name comes last, so that whatever a player writes in it is never taken for another field.
        var nameStart = content.IndexOf(AppConsts.HudNameField, StringComparison.Ordinal);
        var head = nameStart < 0 ? content : content[..nameStart];
        var parts = head.Split(AppConsts.HudFieldSeparator);

        Kind = parts[0];
        Name = nameStart < 0 ? string.Empty : content[(nameStart + AppConsts.HudNameField.Length)..];

        foreach (var part in parts.Skip(1))
        {
            var separator = part.IndexOf(AppConsts.HudValueSeparator);

            if (separator > 0)
                fields[part[..separator]] = part[(separator + 1)..];
        }
    }

    public string Kind { get; }

    public string Name { get; }

    public string Text(string field)
    {
        return fields.TryGetValue(field, out var value) ? value : throw new FormatException($"The line has no {field}.");
    }

    public int Number(string field)
    {
        var text = Text(field);

        return int.Parse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }

    // The plugin of a game server may be older than this program.
    public int NumberOr(string field, int missing)
    {
        return fields.ContainsKey(field) ? Number(field) : missing;
    }

    public T Choice<T>(string field) where T : struct, Enum
    {
        var text = Text(field);

        return Enum.TryParse<T>(text, true, out var value) && Enum.IsDefined(value) ? value : throw new FormatException($"The line has an unknown {field}.");
    }
}
