using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Xunit;

namespace OthMods.ReleaseManifest.Tests;

public class ManifestFormatTests
{
    private static readonly byte[] Zip = { 1, 2, 3 };
    private static readonly Download Good = new("https://example.org/a.zip", Hash.Of(Zip), Zip.Length);

    /// <summary>The names and their place are a contract with the launchers already installed (ADR-028).</summary>
    [Fact]
    public void WritesTheFormatTheLauncherReads()
    {
        var manifest = new Manifest(
            Manifest.CurrentSchema,
            "v1.0.0",
            new BepInExBuild("6.0.0-be.794", new Download("https://w", "aa", 1), new Download("https://l", "bb", 2)),
            new[] { new ModEntry("oth.horn", "Klaxon été", "0.2.0", "BepInEx/plugins/OTH.Horn.dll", "https://m", "cc", 3) });

        Assert.Equal("""
            {
              "schema": 1,
              "release": "v1.0.0",
              "bepinex": {
                "version": "6.0.0-be.794",
                "windows": {
                  "url": "https://w",
                  "sha256": "aa",
                  "size": 1
                },
                "linux": {
                  "url": "https://l",
                  "sha256": "bb",
                  "size": 2
                }
              },
              "mods": [
                {
                  "id": "oth.horn",
                  "name": "Klaxon été",
                  "version": "0.2.0",
                  "path": "BepInEx/plugins/OTH.Horn.dll",
                  "url": "https://m",
                  "sha256": "cc",
                  "size": 3
                }
              ]
            }

            """.ReplaceLineEndings("\n"), manifest.ToJson());
    }

    [Fact]
    public void LeavesBepInExOutWhenNotNamed() =>
        Assert.DoesNotContain("bepinex", new Manifest(1, "v1.0.0", null, Array.Empty<ModEntry>()).ToJson(), StringComparison.Ordinal);

    [Fact]
    public Task AcceptsTheZipsThatAreAsDescribed() => new BepInExBuild("6", Good, Good).VerifyAsync(_ => Task.FromResult(Zip));

    [Fact]
    public async Task RefusesAZipWhoseHashDiffers()
    {
        var build = new BepInExBuild("6", Good, Good with { Url = "https://example.org/linux.zip", Sha256 = "00" });

        ReleaseException refusal = await Assert.ThrowsAsync<ReleaseException>(() => build.VerifyAsync(_ => Task.FromResult(Zip)));

        Assert.StartsWith("https://example.org/linux.zip is 3 bytes", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RefusesAWindowsZipWhoseSizeDiffers()
    {
        var build = new BepInExBuild("6", Good with { Url = "https://example.org/windows.zip", Size = 4 }, Good);

        ReleaseException refusal = await Assert.ThrowsAsync<ReleaseException>(() => build.VerifyAsync(_ => Task.FromResult(Zip)));

        Assert.StartsWith("https://example.org/windows.zip is 3 bytes", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://b/BepInEx-Unity.IL2CPP-win-x64-7%2Ba.zip", "https://b/BepInEx-Unity.IL2CPP-linux-x64-6%2Ba.zip")]
    [InlineData("https://b/BepInEx-Unity.IL2CPP-linux-x64-6%2Ba.zip", "https://b/BepInEx-Unity.IL2CPP-win-x64-6%2Ba.zip")]
    [InlineData("http://b/BepInEx-Unity.IL2CPP-win-x64-6%2Ba.zip", "https://b/BepInEx-Unity.IL2CPP-linux-x64-6%2Ba.zip")]
    [InlineData("https://b/BepInEx-Unity.IL2CPP-win-x64-6%2Ba.zip", "https://b/BepInEx-Unity.IL2CPP-linux-x64-5%2Ba.zip")]
    public void RefusesAnAddressThatIsNotTheVersionsForItsSystem(string windows, string linux) =>
        Assert.Contains("which is not an https address with", Assert.Throws<ReleaseException>(() => BepInExBuild.Parse(
            $$"""{"version":"6","windows":{"url":"{{windows}}","sha256":"aa","size":1},"linux":{"url":"{{linux}}","sha256":"aa","size":1} }""")).Message, StringComparison.Ordinal);

    [Fact]
    public void RefusesABepInExFileWithoutTheLinuxZip() =>
        Assert.Contains("cannot be read", Assert.Throws<ReleaseException>(() => BepInExBuild.Parse("""{"version":"6","windows":{"url":"https://w","sha256":"aa","size":1} }""")).Message, StringComparison.Ordinal);

    /// <summary>ADR-027: the build the launcher installs is the one the mods are built against.</summary>
    [Fact]
    public void TheRepositorysBepInExFileNamesTheBuildOfEveryMod()
    {
        string repository = Repository();
        string version = BepInExBuild.Parse(File.ReadAllText(Path.Combine(repository, "release", "bepinex.json"))).Version;
        string[] built = Directory.GetFiles(Path.Combine(repository, "src"), "*.csproj", SearchOption.AllDirectories)
            .SelectMany(project => XDocument.Load(project).Descendants("PackageReference"))
            .Where(package => (string?)package.Attribute("Include") == "BepInEx.Unity.IL2CPP")
            .Select(package => (string)package.Attribute("Version")!)
            .ToArray();

        Assert.NotEmpty(built);
        Assert.All(built, other => Assert.Equal(version, other));
    }

    /// <summary>A mistyped id or path would only show on the day of a release.</summary>
    [Fact]
    public void TheRepositorysReplacedModsAreThoseOfItsOwnMods()
    {
        string repository = Repository();
        string source = string.Concat(Directory.GetFiles(Path.Combine(repository, "src"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        var replaced = ReplacedMods.Parse(File.ReadAllText(Path.Combine(repository, "release", "replaced-mods.json")));

        Assert.NotEmpty(replaced);
        Assert.All(replaced.Keys, id => Assert.Contains($"\"{id}\"", source, StringComparison.Ordinal));
    }

    // Not [CallerFilePath]: PathMap writes the repository's folder out of it.
    private static string Repository()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "oth-mods.slnx")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("the tests do not run from the repository");
    }
}
