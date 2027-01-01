using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using L4D2MatchStream.Addons.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Addons;

public class WorkshopInstaller(HttpClient http, AddonSettings settings, ILogger<WorkshopInstaller> logger)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public async Task<bool> InstallAsync(CancellationToken cancellationToken)
    {
        if (settings.Directory.Length == 0)
            return true;

        // The folder only exists after the game was installed, at the first sign-in to Steam.
        if (!Directory.Exists(settings.Directory))
            return false;

        var ids = settings.Workshop
            .Where(id => Regex.IsMatch(id, AppConsts.WorkshopIdPattern))
            .Distinct()
            .ToList();

        if (ids.Count != settings.Workshop.Length)
            logger.LogWarning("The Workshop items are numbers, one each: the others in Stream:Addons:Workshop were left out.");

        var files = ids.Count == 0 ? [] : await FilesAsync(ids, cancellationToken);

        if (files is null)
            return false;

        var installed = true;

        foreach (var id in ids)
        {
            var file = files.FirstOrDefault(found => found.Id == id);

            installed &= file is not null && await InstallAsync(file, cancellationToken);
        }

        RemoveWhatLeftTheList(ids);

        return installed;
    }

    private async Task<List<WorkshopFile>?> FilesAsync(List<string> ids, CancellationToken cancellationToken)
    {
        var fields = new Dictionary<string, string>
        {
            [AppConsts.WorkshopCountField] = ids.Count.ToString(CultureInfo.InvariantCulture)
        };

        for (var index = 0; index < ids.Count; index++)
            fields[string.Format(CultureInfo.InvariantCulture, AppConsts.WorkshopItemField, index)] = ids[index];

        try
        {
            using var form = new FormUrlEncodedContent(fields);
            using var response = await http.PostAsync(AppConsts.WorkshopDetailsUrl, form, cancellationToken);

            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var answer = JsonSerializer.Deserialize<WorkshopAnswer>(text, Options);

                return answer?.Response?.Files;
            }

            logger.LogWarning("Steam answered {Status} about the Workshop items.", response.StatusCode);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Steam could not be reached about the Workshop items: {Message}", exception.Message);
        }
        catch (JsonException exception)
        {
            logger.LogWarning("The answer of Steam about the Workshop items could not be read: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Steam took too long to answer about the Workshop items.");
        }

        return null;
    }

    private async Task<bool> InstallAsync(WorkshopFile file, CancellationToken cancellationToken)
    {
        var hasAddress = Uri.TryCreate(file.Address, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps;

        if (file.Result != AppConsts.WorkshopFound || file.Game != AppConsts.GameAppId || !hasAddress)
        {
            logger.LogWarning("The Workshop item {Id} was not installed: Steam gave no file of the game for it.", file.Id);

            return false;
        }

        var path = Path.Combine(settings.Directory, AppConsts.WorkshopFilePrefix + file.Id + AppConsts.AddonExtension);
        var updatedAt = DateTimeOffset.FromUnixTimeSeconds(file.UpdatedAt).UtcDateTime;
        var current = new FileInfo(path);

        if (current.Exists && current.Length == file.Size && current.LastWriteTimeUtc == updatedAt)
            return true;

        // The game only finds whole files: the download goes to another name and takes the place of the addon when it is complete.
        var partial = path + AppConsts.PartialExtension;

        // The time limit of the requests ends when the answer starts, and an addon can be hundreds of megabytes: this one covers the whole download.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        limit.CancelAfter(AppConsts.AddonDownloadTimeout);

        try
        {
            using var response = await http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, limit.Token);

            response.EnsureSuccessStatusCode();

            var content = response.Content;

            await using var source = await content.ReadAsStreamAsync(limit.Token);
            await using var target = File.Create(partial);

            var buffer = new byte[AppConsts.AddonCopyBufferSize];
            var copied = 0L;

            // An answer that goes past the size Steam gave is not the addon: the copy stops there instead of filling the disk.
            for (var read = await source.ReadAsync(buffer, limit.Token); read > 0 && copied <= file.Size; read = await source.ReadAsync(buffer, limit.Token))
            {
                await target.WriteAsync(buffer.AsMemory(0, read), limit.Token);

                copied += read;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("The Workshop item {Id} could not be downloaded: {Message}", file.Id, exception.Message);

            File.Delete(partial);

            return false;
        }

        var downloaded = new FileInfo(partial);

        if (downloaded.Length != file.Size)
        {
            logger.LogWarning("The Workshop item {Id} came with {Length} bytes instead of {Size} and was discarded.", file.Id, downloaded.Length, file.Size);

            File.Delete(partial);

            return false;
        }

        File.SetLastWriteTimeUtc(partial, updatedAt);
        File.Move(partial, path, true);

        logger.LogInformation("The addon {Title} (Workshop item {Id}) was installed.", file.Title, file.Id);

        return true;
    }

    private void RemoveWhatLeftTheList(List<string> ids)
    {
        var kept = ids
            .Select(id => AppConsts.WorkshopFilePrefix + id + AppConsts.AddonExtension)
            .ToHashSet();

        // Only the files this program brought have this prefix: an addon copied by hand stays.
        var files = Directory.EnumerateFiles(settings.Directory, AppConsts.WorkshopFilePrefix + "*");

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);

            if (kept.Contains(name))
                continue;

            File.Delete(file);

            if (name.EndsWith(AppConsts.AddonExtension, StringComparison.Ordinal))
                logger.LogInformation("The addon {Name} left the list and was removed.", name);
        }
    }
}
