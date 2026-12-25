using System.Text.Json.Serialization;

namespace L4D2MatchStream.Addons.Models;

public class WorkshopFile
{
    [JsonPropertyName("publishedfileid")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("result")]
    public int Result { get; init; }

    [JsonPropertyName("consumer_app_id")]
    public int Game { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("file_url")]
    public string? Address { get; init; }

    [JsonPropertyName("file_size")]
    public long Size { get; init; }

    [JsonPropertyName("time_updated")]
    public long UpdatedAt { get; init; }
}
