using System.Globalization;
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
        return await GetAsync<ServerLive>(AppConsts.ServerLivePath + settings.ServerPublicId, cancellationToken);
    }

    public async Task<IReadOnlyList<MatchSummary>?> MatchesAsync(CancellationToken cancellationToken)
    {
        var server = Uri.EscapeDataString(settings.ServerPublicId);
        var page = await GetAsync<MatchPage>(AppConsts.MatchesPath + AppConsts.MatchesOfServerQuery + server, cancellationToken);

        return page?.Items;
    }

    public async Task<MatchDetails?> MatchAsync(int id, CancellationToken cancellationToken)
    {
        var number = id.ToString(CultureInfo.InvariantCulture);

        return await GetAsync<MatchDetails>(AppConsts.MatchesPath + AppConsts.UrlSeparator + number, cancellationToken);
    }

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken) where T : class
    {
        try
        {
            using var response = await http.GetAsync(path, cancellationToken);

            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
                return JsonSerializer.Deserialize<T>(text, Options);

            logger.LogWarning("The site answered {Status} for {Path}.", response.StatusCode, path);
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
