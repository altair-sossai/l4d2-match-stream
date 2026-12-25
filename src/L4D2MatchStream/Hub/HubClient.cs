using System.Globalization;
using System.Net.Http.Json;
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

    public async Task<BroadcastPlan?> PlanAsync(CancellationToken cancellationToken)
    {
        return await SendWithKeyAsync<BroadcastPlan>(HttpMethod.Get, AppConsts.BroadcastPlanPath, cancellationToken);
    }

    public async Task<YouTubeToken?> YouTubeTokenAsync(CancellationToken cancellationToken)
    {
        return await SendWithKeyAsync<YouTubeToken>(HttpMethod.Post, AppConsts.YouTubeTokenPath, cancellationToken);
    }

    public async Task<ServerLive?> LiveAsync(string server, CancellationToken cancellationToken)
    {
        var escaped = Uri.EscapeDataString(server);

        return await GetAsync<ServerLive>(AppConsts.ServerLivePath + escaped, cancellationToken);
    }

    public async Task<IReadOnlyList<MatchSummary>?> MatchesAsync(string server, CancellationToken cancellationToken)
    {
        var escaped = Uri.EscapeDataString(server);
        var page = await GetAsync<MatchPage>(AppConsts.MatchesPath + AppConsts.MatchesOfServerQuery + escaped, cancellationToken);

        return page?.Items;
    }

    public async Task<MatchDetails?> MatchAsync(int id, CancellationToken cancellationToken)
    {
        var number = id.ToString(CultureInfo.InvariantCulture);

        return await GetAsync<MatchDetails>(AppConsts.MatchesPath + AppConsts.UrlSeparator + number, cancellationToken);
    }

    public async Task OnAirAsync(string video, CancellationToken cancellationToken)
    {
        var report = new OnAirReport
        {
            VideoId = video
        };

        using var request = new HttpRequestMessage(HttpMethod.Put, AppConsts.OnAirPath);
        request.Headers.TryAddWithoutValidation(AppConsts.KeyHeader, settings.Key);
        request.Content = JsonContent.Create(report, options: Options);

        await TextAsync(request, cancellationToken);
    }

    public async Task OffAirAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, AppConsts.OnAirPath);
        request.Headers.TryAddWithoutValidation(AppConsts.KeyHeader, settings.Key);

        await TextAsync(request, cancellationToken);
    }

    private async Task<T?> SendWithKeyAsync<T>(HttpMethod method, string path, CancellationToken cancellationToken) where T : class
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation(AppConsts.KeyHeader, settings.Key);

        return await SendAsync<T>(request, cancellationToken);
    }

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);

        return await SendAsync<T>(request, cancellationToken);
    }

    private async Task<T?> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken) where T : class
    {
        var text = await TextAsync(request, cancellationToken);

        if (text is null)
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(text, Options);
        }
        catch (JsonException exception)
        {
            logger.LogWarning("The answer of the site could not be read: {Message}", exception.Message);
        }

        return null;
    }

    private async Task<string?> TextAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);

            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
                return text;

            logger.LogWarning("The site answered {Status} for {Url}.", response.StatusCode, request.RequestUri);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The site could not be reached: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The site took too long to answer.");
        }

        return null;
    }
}
