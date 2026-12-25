using System.Text.Json.Serialization;

namespace L4D2MatchStream.Addons.Models;

public class WorkshopResponse
{
    [JsonPropertyName("publishedfiledetails")]
    public List<WorkshopFile> Files { get; init; } = [];
}
