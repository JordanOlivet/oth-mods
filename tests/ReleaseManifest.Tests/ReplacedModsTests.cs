using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace OthMods.ReleaseManifest.Tests;

public sealed class ReplacedModsTests : IDisposable
{
    private readonly ReleaseFolder folder = new();

    public void Dispose() => folder.Dispose();

    private static IReadOnlyDictionary<string, ReplacedMod[]> Replaced(string id, string path) =>
        ReplacedMods.Parse($$"""{"{{id}}":[{"name":"Old Horn","path":"{{path}}"}]}""");

    private Manifest Manifest()
    {
        folder.Add("OTH.Horn.dll", ReleaseFolder.Plugin("oth.horn", "Horn", "0.2.0"));
        folder.Add("OTH.Lamp.dll", ReleaseFolder.Plugin("oth.lamp", "Lamp", "0.2.0", assembly: "OTH.Lamp"));
        return folder.Build();
    }

    [Fact]
    public void WritesWhatAModReplacesAndNothingForTheOthers()
    {
        Manifest manifest = Manifest();

        manifest = manifest with { Mods = ReplacedMods.AddTo(manifest.Mods, Replaced("oth.horn", "Mods/OldHorn.dll")) };

        Assert.Equal(new ReplacedMod("Old Horn", "Mods/OldHorn.dll"), Assert.Single(manifest.Mods[0].Replaces!));
        Assert.Equal(1, manifest.ToJson().Split("\"replaces\"").Length - 1);
    }

    [Fact]
    public void RefusesAnIdTheReleaseDoesNotCarry()
    {
        var error = Assert.Throws<ReleaseException>(() => ReplacedMods.AddTo(Manifest().Mods, Replaced("oth.hron", "Mods/OldHorn.dll")));

        Assert.Contains("oth.hron", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RefusesAModOfTheReleaseItself()
    {
        var error = Assert.Throws<ReleaseException>(() => ReplacedMods.AddTo(Manifest().Mods, Replaced("oth.horn", "BepInEx/plugins/OTH.Lamp.dll")));

        Assert.Contains("is a mod of this release", error.Message, StringComparison.Ordinal);
    }

    // A second block for one mod would silently win over the first.
    [Theory]
    [InlineData("""{"a":[{"name":"X","path":"Mods/X.dll"}],"a":[{"name":"Y","path":"Mods/Y.dll"}]}""")]
    [InlineData("""{"a":null}""")]
    [InlineData("""{"a":[null]}""")]
    [InlineData("""{"a":[{"name":" ","path":"Mods/X.dll"}]}""")]
    [InlineData("""{"a":[{"path":"Mods/X.dll"}]}""")]
    public void RefusesAFileThatSaysLessThanItSeems(string json)
    {
        Assert.Throws<ReleaseException>(() => ReplacedMods.Parse(json));
    }

    [Theory]
    [InlineData("Mods\\\\OldHorn.dll")]
    [InlineData("../OldHorn.dll")]
    [InlineData("Mods/../GameAssembly.dll")]
    [InlineData("GameAssembly.dll")]
    [InlineData("Mods/OldHorn.txt")]
    [InlineData("/Mods/OldHorn.dll")]
    public void RefusesAPathThatIsNotAMods(string path)
    {
        Assert.Throws<ReleaseException>(() => Replaced("oth.horn", path));
    }

    [Theory]
    [InlineData("Mods/OldHorn.dll")]
    [InlineData("BepInEx/plugins/Old Horn/Old.Horn.dll")]
    public void AcceptsAModsPath(string path)
    {
        Assert.Equal(path, Replaced("oth.horn", path).Values.Single().Single().Path);
    }
}
