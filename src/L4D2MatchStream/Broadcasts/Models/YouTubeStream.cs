using System.Text.Json;
using System.Text.Json.Nodes;

namespace L4D2MatchStream.Broadcasts.Models;

public class YouTubeStream
{
    public required string Id { get; init; }

    public required string Title { get; init; }

    public required string IngestUrl { get; init; }

    public static YouTubeStream From(JsonNode item)
    {
        var ingestion = item["cdn"]?["ingestionInfo"];
        var address = ingestion?["rtmpsIngestionAddress"] ?? ingestion?["ingestionAddress"];
        var name = ingestion?["streamName"];

        if (item["id"] is null || item["snippet"]?["title"] is null || address is null || name is null)
            throw new JsonException("YouTube sent a stream without its address.");

        return new YouTubeStream
        {
            Id = item["id"]!.GetValue<string>(),
            Title = item["snippet"]!["title"]!.GetValue<string>(),
            IngestUrl = address.GetValue<string>() + AppConsts.IngestSeparator + name.GetValue<string>()
        };
    }
}
