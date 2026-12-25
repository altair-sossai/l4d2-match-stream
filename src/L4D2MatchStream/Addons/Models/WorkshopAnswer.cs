using System.Text.Json.Serialization;

namespace L4D2MatchStream.Addons.Models;

public class WorkshopAnswer
{
    [JsonPropertyName("response")]
    public WorkshopResponse? Response { get; init; }
}
