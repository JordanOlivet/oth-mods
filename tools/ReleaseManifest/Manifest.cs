using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace OthMods.ReleaseManifest;

/// <summary>
/// The manifest.json of a release (ADR-028). Programs on players' machines read it for years: a field is added
/// freely, and never renamed, removed or given another meaning without a new <see cref="CurrentSchema"/>.
/// </summary>
internal sealed record Manifest(
    [property: JsonPropertyName("schema")] int Schema,
    [property: JsonPropertyName("release")] string Release,
    [property: JsonPropertyName("bepinex"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] BepInExBuild? BepInEx,
    [property: JsonPropertyName("mods")] IReadOnlyList<ModEntry> Mods)
{
    public const int CurrentSchema = 1;
    public const string FileName = "manifest.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        // The file is not embedded in HTML: a name keeps its accents readable.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string ToJson() => JsonSerializer.Serialize(this, Options) + "\n";
}

/// <param name="Path">The file, from the game folder, whose file version is the version installed.</param>
/// <param name="Url">The download: a .zip is extracted over the game folder, anything else is the file at <paramref name="Path"/>.</param>
/// <param name="Replaces">The third-party mods it takes the place of, or null.</param>
internal sealed record ModEntry(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("replaces"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ReplacedMod>? Replaces = null);

/// <summary>The BepInEx build the set was tested on (ADR-027), as release/bepinex.json gives it.</summary>
/// <param name="Windows">For Windows, and for Proton on Linux.</param>
/// <param name="Linux">For the game's native Linux version.</param>
internal sealed record BepInExBuild(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("windows")] Download Windows,
    [property: JsonPropertyName("linux")] Download Linux)
{
    private static readonly JsonSerializerOptions Strict = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    public static BepInExBuild Parse(string json)
    {
        BepInExBuild build;
        try
        {
            build = JsonSerializer.Deserialize<BepInExBuild>(json, Strict) ?? throw new ReleaseException("the BepInEx file is empty");
        }
        catch (JsonException error)
        {
            throw new ReleaseException($"the BepInEx file cannot be read: {error.Message}");
        }
        CheckAddress(build.Windows, "win-x64", build.Version);
        CheckAddress(build.Linux, "linux-x64", build.Version);
        return build;
    }

    // A version changed without its addresses, or the two zips swapped, would pass the hashes.
    private static void CheckAddress(Download zip, string system, string version)
    {
        string name = $"/BepInEx-Unity.IL2CPP-{system}-{version}%2B";
        if (!zip.Url.StartsWith("https://", StringComparison.Ordinal) || !zip.Url.Contains(name, StringComparison.Ordinal))
            throw new ReleaseException($"the BepInEx file gives \"{zip.Url}\" for {system}, which is not an https address with {name}");
    }

    /// <summary>Downloads both zips: a dead address or a wrong hash would reach every player.</summary>
    public Task VerifyAsync(Func<Uri, Task<byte[]>> download) =>
        Task.WhenAll(VerifyAsync(Windows, download), VerifyAsync(Linux, download));

    private static async Task VerifyAsync(Download zip, Func<Uri, Task<byte[]>> download)
    {
        byte[] content = await download(new Uri(zip.Url));
        string sha256 = Hash.Of(content);
        if (sha256 != zip.Sha256 || content.Length != zip.Size)
            throw new ReleaseException($"{zip.Url} is {content.Length} bytes, SHA-256 {sha256}; the BepInEx file says {zip.Size} bytes, {zip.Sha256}");
    }
}

internal sealed record Download(
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("size")] long Size);

internal static class Hash
{
    public static string Of(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));
}

/// <summary>The release cannot be described; the message says which file and why.</summary>
internal sealed class ReleaseException(string message) : Exception(message);
