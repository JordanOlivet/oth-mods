using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace OthMods.ReleaseManifest;

/// <summary>
/// The release the players have, described from its own files rather than its manifest: the releases up to v0.2.1
/// have none.
/// </summary>
internal sealed record LatestRelease(string Tag, IReadOnlyList<ModEntry> Mods)
{
    /// <returns>The repository's latest published release, or null when it has none.</returns>
    public static async Task<LatestRelease?> ReadAsync(HttpClient client, string repository)
    {
        // GitHub refuses a request without a User-Agent.
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{repository}/releases/latest");
        request.Headers.Add("User-Agent", "ReleaseManifest");
        using HttpResponseMessage response = await client.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        using JsonDocument release = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        string[] files = release.RootElement.GetProperty("assets").EnumerateArray()
            .Select(asset => asset.GetProperty("browser_download_url").GetString()!)
            .Where(url => Path.GetExtension(url) is ".dll" or ".zip")
            .ToArray();
        ModEntry[] mods = await Task.WhenAll(files.Select(async url =>
        {
            int name = url.LastIndexOf('/') + 1;
            return ManifestBuilder.Describe(url[..name], url[name..], await client.GetByteArrayAsync(new Uri(url)));
        }));
        return new LatestRelease(release.RootElement.GetProperty("tag_name").GetString()!, mods);
    }
}
