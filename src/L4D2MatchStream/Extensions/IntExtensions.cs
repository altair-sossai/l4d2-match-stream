using System.Globalization;

namespace L4D2MatchStream.Extensions;

public static class IntExtensions
{
    // With a comma at the thousands on every machine, whatever its language.
    public static string WithThousandsSeparator(this int value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
