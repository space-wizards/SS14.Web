using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SS14.Auth.Shared.EngineVersions;

namespace SS14.Auth.EngineVersions;

/// <summary>
/// Fetches the engine manifest and stores it in the database.
/// </summary>
public sealed class EngineManifestUpdater(
    HttpClient httpClient,
    EngineVersionManager versionManager,
    EngineVersionCache cache,
    IOptions<EngineVersionOptions> options,
    ILogger<EngineManifestUpdater> logger)
{
    public async Task Update(CancellationToken cancel)
    {
        var changed = await versionManager.UpdateFromManifest(FetchManifest, cancel);
        logger.LogInformation("Checked engine manifest, changed: {Changed}", changed);

        await cache.Reload(cancel);
    }

    private async Task<IReadOnlyDictionary<string, EngineManifestEntry>> FetchManifest(CancellationToken cancel)
    {
        // The query parameter avoids getting an outdated manifest from a cache.
        var url = $"{options.Value.ManifestUrl}?nocache={Guid.NewGuid():N}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

        using var response = await httpClient.SendAsync(request, cancel);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Dictionary<string, EngineManifestEntry>>(cancel)
               ?? throw new InvalidDataException("Engine manifest is null");
    }
}
