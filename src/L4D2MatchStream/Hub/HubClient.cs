using System.Text.Json;
using System.Text.Json.Serialization;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Hub;

public class HubClient(HttpClient http, HubSettings settings, ILogger<HubClient> logger) : IHubClient
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public async Task<ServerLive?> LiveAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(AppConsts.ServerLivePath + settings.ServerPublicId, cancellationToken);

            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
                return JsonSerializer.Deserialize<ServerLive>(text, Options);

            logger.LogWarning("The site answered {Status} for the server {Server}.", response.StatusCode, settings.ServerPublicId);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The site could not be reached: {Message}", exception.Message);
        }
        catch (JsonException exception)
        {
            logger.LogWarning("The answer of the site could not be read: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The site took too long to answer.");
        }

        return null;
    }
}
