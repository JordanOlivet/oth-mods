using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace OthMods.ReleaseManifest.Tests;

/// <summary>The whole tool, GitHub made up.</summary>
public sealed class ProgramTests : IDisposable
{
    private const string Latest = "https://api.github.com/repos/Owner/mods/releases/latest";
    private const string Published = "https://github.com/Owner/mods/releases/download/v0.9.0/OTH.Horn.dll";

    private readonly ReleaseFolder folder = new();
    private readonly MadeUpWeb web = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    private string ManifestFile => Path.Combine(folder.Root, "manifest.json");

    public void Dispose()
    {
        folder.Dispose();
        web.Dispose();
        output.Dispose();
        errors.Dispose();
    }

    private async Task<int> Run(params string[] args)
    {
        using var client = new HttpClient(web, disposeHandler: false);
        return await Program.RunAsync(args, client, output, errors);
    }

    private Task<int> Run() => Run("Owner/mods", "v1.0.0", folder.Root, "none");

    private void Publish(byte[] horn)
    {
        web.Pages[Latest] = System.Text.Encoding.UTF8.GetBytes($$"""
            {"tag_name":"v0.9.0","assets":[{"browser_download_url":"{{Published}}"},{"browser_download_url":"https://github.com/Owner/mods/releases/download/v0.9.0/manifest.json"}]}
            """);
        web.Pages[Published] = horn;
    }

    [Fact]
    public async Task WritesTheManifestOfAFirstRelease()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));

        Assert.Equal(0, await Run());
        Assert.Contains("\"version\": \"0.2.0\"", await File.ReadAllTextAsync(ManifestFile), StringComparison.Ordinal);
        Assert.Contains("has no published release", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task WritesTheBepInExBuildAndTheReplacedModsOfTheReleaseFolder()
    {
        string release = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string Zip(string system)
            {
                string url = $"https://example.org/BepInEx-Unity.IL2CPP-{system}-6.0.0-be.794%2Babc.zip";
                web.Pages[url] = new byte[] { 1 };
                return $$"""{"url":"{{url}}","sha256":"{{Hash.Of(new byte[] { 1 })}}","size":1}""";
            }
            await File.WriteAllTextAsync(Path.Combine(release, "bepinex.json"), $$"""{"version":"6.0.0-be.794","windows":{{Zip("win-x64")}},"linux":{{Zip("linux-x64")}}}""");
            await File.WriteAllTextAsync(Path.Combine(release, "replaced-mods.json"), """{"oth.horn":[{"name":"Old Horn","path":"Mods/OldHorn.dll"}]}""");
            folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));

            Assert.Equal(0, await Run("Owner/mods", "v1.0.0", folder.Root, release));
            string json = await File.ReadAllTextAsync(ManifestFile);
            Assert.Contains("6.0.0-be.794", json, StringComparison.Ordinal);
            Assert.Contains("Mods/OldHorn.dll", json, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(release, recursive: true);
        }
    }

    [Fact]
    public async Task AcceptsTheFileOfTheLatestReleaseAgain()
    {
        Publish(folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0")));

        Assert.Equal(0, await Run());
        Assert.Contains("follows v0.9.0", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AcceptsANewVersion()
    {
        Publish(ReleaseFolder.Plugin("oth.horn", "Horn", "0.9.0"));
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.10.0"));

        Assert.Equal(0, await Run());
    }

    [Theory]
    [InlineData("oth.horn", "Another name", "0.2.0", "is not the file published under that version")]
    [InlineData("oth.horn", "Horn", "0.1.0", "is older than the latest release's, 0.2.0")]
    [InlineData("oth.other", "Other", "0.2.0", "Horn is in the latest release and not in this one")]
    public async Task RefusesASetThatDoesNotFollowTheLatestRelease(string id, string name, string version, string message)
    {
        Publish(ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin(id, name, version));
        folder.Add("manifest.json", new byte[] { 1 });

        Assert.Equal(1, await Run());
        Assert.Contains(message, errors.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(ManifestFile), "the manifest of an earlier run is left beside the files");
    }

    [Fact]
    public async Task SaysWhenGitHubDoesNotAnswer()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));
        web.Missing = HttpStatusCode.Forbidden;

        Assert.Equal(1, await Run());
        Assert.Contains("403", errors.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AsksForTheReleaseFolderToBeNamed()
    {
        Assert.Equal(2, await Run("Owner/mods", "v1.0.0", folder.Root));
        Assert.Contains("usage:", errors.ToString(), StringComparison.Ordinal);
    }

    private sealed class MadeUpWeb : HttpMessageHandler
    {
        public Dictionary<string, byte[]> Pages { get; } = new();

        public HttpStatusCode Missing { get; set; } = HttpStatusCode.NotFound;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(Pages.TryGetValue(request.RequestUri!.AbsoluteUri, out byte[]? page)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(page) }
                : new HttpResponseMessage(Missing));
    }
}
