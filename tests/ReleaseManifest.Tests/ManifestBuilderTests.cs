using System.Linq;
using Xunit;

namespace OthMods.ReleaseManifest.Tests;

public sealed class ManifestBuilderTests : System.IDisposable
{
    private readonly ReleaseFolder folder = new();

    public void Dispose() => folder.Dispose();

    [Fact]
    public void DescribesADllByItsPlugin()
    {
        byte[] dll = folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));

        Assert.Equal(
            new ModEntry("oth.horn", "Horn", "0.2.0", "BepInEx/plugins/OTH.Horn.dll",
                "https://github.com/Owner/mods/releases/download/v1.0.0/OTH.Horn.dll", Hash.Of(dll), dll.Length),
            Assert.Single(folder.Build().Mods));
    }

    [Fact]
    public void DescribesAZipByTheOnePluginItHolds()
    {
        byte[] zip = folder.AddZip("Bridge-0.1.0.zip",
            ("BepInEx/plugins/Bridge/Library.dll", ReleaseFolder.Library()),
            ("BepInEx/plugins/Bridge/Bridge.dll", ReleaseFolder.Plugin("bridge", "Bridge", "0.1.0")),
            ("BepInEx/plugins/Bridge/LICENSE.txt", new byte[] { 1 }));

        Assert.Equal(
            new ModEntry("bridge", "Bridge", "0.1.0", "BepInEx/plugins/Bridge/Bridge.dll",
                "https://github.com/Owner/mods/releases/download/v1.0.0/Bridge-0.1.0.zip", Hash.Of(zip), zip.Length),
            Assert.Single(folder.Build().Mods));
    }

    [Fact]
    public void ListsTheModsByFileNameAndLeavesAnEarlierManifestOut()
    {
        folder.Add("OTH.B.dll", ReleaseFolder.Plugin("b", "B", "0.1.0", assembly: "OTH.B"));
        folder.Add("OTH.A.dll", ReleaseFolder.Plugin("a", "A", "0.1.0", assembly: "OTH.A"));
        folder.Add("manifest.json", new byte[] { 1 });

        Assert.Equal("a b", string.Join(" ", folder.Build().Mods.Select(mod => mod.Id)));
    }

    [Fact]
    public void RefusesAPluginVersionThatIsNotTheFileVersion()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.3.0", fileVersion: "0.2.0.0"));

        Assert.Contains("its plugin version is 0.3.0 and its file version 0.2.0.0", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0.3")]
    [InlineData("0.3.0.1")]
    [InlineData("0.3.0-beta")]
    [InlineData("0.03.0")]
    public void RefusesAVersionThatIsNotThreeNumbers(string version)
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", version, fileVersion: "0.3.0.0"));

        Assert.Contains("is not three numbers", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesADllWithoutAPlugin()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Library());

        Assert.Contains("holds no BepInEx plugin", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesTheTestMod()
    {
        folder.Add("OTH.CoDriver.dll", ReleaseFolder.Plugin("oth.codriver", "CoDriver", "0.1.0"));

        Assert.Contains("is the test mod", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesAFileThatIsNotADownloadOfAMod()
    {
        folder.Add("OTH.Horn.pdb", new byte[] { 1 });

        Assert.Contains("OTH.Horn.pdb is neither", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesAnEmptyFolder() =>
        Assert.Contains("holds no file to publish", folder.Refusal(), System.StringComparison.Ordinal);

    [Fact]
    public void RefusesTheSameModTwice()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));
        folder.Add("OTH.Horn2.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.3.0", assembly: "OTH.Horn2"));

        Assert.StartsWith("oth.horn is in ", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesADllWithTwoPlugins()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.TwoPlugins());

        Assert.Contains("OTH.Horn.dll holds 2 plugins", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesADllThatDoesNotHaveItsAssemblysName()
    {
        folder.Add("OTH.Horn-1.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));

        Assert.Contains("name it OTH.Horn.dll", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesANameGitHubWouldChange()
    {
        folder.AddZip("Bridge (1).zip", ("BepInEx/plugins/Bridge.dll", ReleaseFolder.Plugin("bridge", "Bridge", "0.1.0")));

        Assert.StartsWith("Bridge (1).zip: a file to publish is named with", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesAFolderAmongTheFiles()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(folder.Root, "more"));

        Assert.Contains("is a folder", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesATagThatIsNotAVersion() =>
        Assert.Contains("is not of the form v1.2.3",
            Assert.Throws<ReleaseException>(() => ManifestBuilder.Build("Owner/mods", "0.3.0 /x", folder.Root, null)).Message, System.StringComparison.Ordinal);

    [Fact]
    public void RefusesAZipThatCannotBeRead()
    {
        folder.Add("Bridge.zip", new byte[] { 1, 2, 3 });

        Assert.StartsWith("Bridge.zip is not a readable zip", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesAZipWithTwoPlugins()
    {
        folder.AddZip("Two.zip",
            ("BepInEx/plugins/A.dll", ReleaseFolder.Plugin("a", "A", "0.1.0")),
            ("BepInEx/plugins/B.dll", ReleaseFolder.Plugin("b", "B", "0.1.0")));

        Assert.Contains("holds 2 BepInEx plugins", folder.Refusal(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesAZipThatIsNotMadeForTheGameFolder()
    {
        folder.AddZip("Bridge.zip", ("Bridge/Bridge.dll", ReleaseFolder.Plugin("bridge", "Bridge", "0.1.0")));

        Assert.Contains("outside BepInEx/plugins/", folder.Refusal(), System.StringComparison.Ordinal);
    }
}
