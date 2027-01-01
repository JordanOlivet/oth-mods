using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace OthMods.ReleaseManifest;

/// <summary>
/// Writes the manifest.json of a release (ADR-028) in the folder that holds the files to publish, and nothing else.
/// Exit code 0: written; 1: the release cannot be described as it stands; 2: wrong arguments.
/// </summary>
internal static class Program
{
    // Said rather than left out, so a launcher never misses the build because an argument was forgotten.
    private const string NoReleaseFolder = "none";
    private const string BepInExFile = "bepinex.json";
    private const string ReplacedModsFile = "replaced-mods.json";

    private static async Task<int> Main(string[] args)
    {
        // The builds' site is slow: one zip of 40 MB took more than HttpClient's 100 s on 2027-01-01.
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        return await RunAsync(args, client, Console.Out, Console.Error);
    }

    public static async Task<int> RunAsync(string[] args, HttpClient client, TextWriter output, TextWriter errors)
    {
        if (args.Length != 4 || args[0].Split('/').Length != 2 || !Directory.Exists(args[2]))
        {
            errors.WriteLine($"usage: ReleaseManifest <owner/repository> <tag> <folder of the files to publish> <folder of {BepInExFile} and {ReplacedModsFile}, or {NoReleaseFolder}>");
            return 2;
        }
        string file = Path.Combine(args[2], Manifest.FileName);
        try
        {
            // A refusal must not leave the manifest of an earlier run beside the files it no longer describes.
            File.Delete(file);
            bool described = args[3] != NoReleaseFolder;
            BepInExBuild? bepInEx = described ? BepInExBuild.Parse(File.ReadAllText(Path.Combine(args[3], BepInExFile))) : null;
            Manifest manifest = ManifestBuilder.Build(args[0], args[1], args[2], bepInEx);
            if (described)
                manifest = manifest with { Mods = ReplacedMods.AddTo(manifest.Mods, ReplacedMods.Parse(File.ReadAllText(Path.Combine(args[3], ReplacedModsFile)))) };
            LatestRelease? latest = await LatestRelease.ReadAsync(client, args[0]);
            if (latest is not null)
                ManifestBuilder.CheckFollows(latest.Mods, manifest.Mods);
            output.WriteLine(latest is null
                ? $"{args[0]} has no published release: nothing to compare with"
                : $"follows {latest.Tag}: no mod left out, no file changed without its version");
            if (bepInEx is not null)
            {
                output.WriteLine($"downloading BepInEx {bepInEx.Version}'s two zips to check them, which can take minutes...");
                await bepInEx.VerifyAsync(client.GetByteArrayAsync);
            }
            File.WriteAllText(file, manifest.ToJson());
            foreach (ModEntry mod in manifest.Mods)
                output.WriteLine($"{mod.Name} {mod.Version}: {mod.Path}, SHA-256 {mod.Sha256}");
            output.WriteLine(bepInEx is null ? "BepInEx: not named" : $"BepInEx {bepInEx.Version}: both zips downloaded, as described");
            output.WriteLine($"written: {Path.GetFullPath(file)}");
            return 0;
        }
        catch (Exception error) when (error is ReleaseException or IOException or UnauthorizedAccessException or HttpRequestException or TaskCanceledException)
        {
            errors.WriteLine($"ReleaseManifest: {error.Message}");
            return 1;
        }
    }
}
