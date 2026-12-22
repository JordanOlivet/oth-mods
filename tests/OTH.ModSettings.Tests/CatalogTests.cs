using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class CatalogTests
{
    private const string Json = """
        [
          { "match": "Performance Fixes", "author": "Someone", "categories": ["PerfFix", "PerfFixVisual"],
            "settings": { "PerfFix/Experimental": { "advanced": true }, "PerfFix/Version": { "hidden": true }, "PerfFix/Gone": { "min": 0 } } },
          { "match": "OTHMenu", "name": "Winters' menu", "author": "Winters", "categories": ["OTHMenu"] }
        ]
        """;

    private static readonly LoadedMod[] Mods =
    [
        new("Performance Fixes", "Performance Fixes", "0.3.1", "h"),
        new("Better Shadows", "Better Shadows", "0.10.2", "Another"),
        new("oth.pebble", "OTH.Pebble", "0.2.0", null),
        new("QuickShift", "A disabled one", "0.1.0", null, Disabled: true),
    ];

    private static readonly FakeEntry[] Entries =
    [
        new("PerfFix/Experimental", false),
        new("PerfFix/Version", 3),
        new("PerfFixVisual/Enabled", true),
        new("BetterShadows/Enabled", true),
        new("OTHMenu/OpenKey", "Shift+F10"),
        new("Unknown/Thing", 1),
        new("Secret/Thing", 1) { HiddenByMod = true },
    ];

    private static List<ModPage> Build() => ModCatalog.Build(
        Mods, new Dictionary<string, IReadOnlyList<IEntry>> { ["oth.pebble"] = [new FakeEntry("General/Multiplier", 2)] }, Entries,
        CompletingFile.Parse(Json), Make.English);

    [Fact]
    public void GivesNoSettingToADisabledCopyOfARunningPlugin()
    {
        List<ModPage> pages = ModCatalog.Build(
            [new("oth.pebble", "Pebble", "0.2.0", null), new("oth.pebble", "Pebble", "0.1.0", null, Disabled: true)],
            new Dictionary<string, IReadOnlyList<IEntry>> { ["oth.pebble"] = [new FakeEntry("General/Multiplier", 2)] }, [],
            CompletingFile.Parse(Json), Make.English);

        Assert.Equal([1, 0], pages.Select(page => page.Settings.Count));
    }

    private static string Ids(ModPage page) => string.Join(' ', page.Settings.Select(setting => setting.Id));

    [Fact]
    public void ListsEveryModByNameWithTheDisabledOnesLast() =>
        Assert.Equal(
            "Better Shadows|OTH.Pebble|Performance Fixes|Unknown|Winters' menu|A disabled one", string.Join('|', Build().Select(page => page.Name)));

    [Fact]
    public void GivesEachModItsCategoriesByTheFileThenByName()
    {
        Dictionary<string, ModPage> pages = Build().ToDictionary(page => page.Id);

        Assert.Equal("PerfFix/Experimental PerfFixVisual/Enabled", Ids(pages["Performance Fixes"]));
        Assert.Equal("BetterShadows/Enabled", Ids(pages["Better Shadows"]));
        Assert.Equal("General/Multiplier", Ids(pages["oth.pebble"]));
        Assert.Equal("Unknown/Thing", Ids(pages["Unknown"]));
        Assert.Empty(pages["QuickShift"].Settings);
        Assert.True(pages["Performance Fixes"].Settings[0].Advanced);
        Assert.Equal("Someone", pages["Performance Fixes"].Author);
    }

    [Fact]
    public void NamesTheFilesSettingsNoModDeclares() =>
        Assert.Equal(["Performance Fixes: PerfFix/Gone"], ModCatalog.Unmatched(Mods, Entries, CompletingFile.Parse(Json)));

    [Fact]
    public void TheEmbeddedFileHoldsOnlyFieldsTheCodeReads()
    {
        CompletingFile file = CompletingFile.Embedded();
        Assert.NotEmpty(file.Mods);
        Assert.All(file.Mods, mod => Assert.NotEqual("", mod.Match));

        using var stream = typeof(CompletingFile).Assembly.GetManifestResourceStream("mods.json")!;
        using JsonDocument document = JsonDocument.Parse(stream);
        foreach (JsonElement mod in document.RootElement.EnumerateArray())
        {
            AssertKnown(mod, typeof(CompletedMod));
            if (!mod.TryGetProperty("settings", out JsonElement settings))
            {
                continue;
            }

            string[] categories = [.. file.ByMatch(mod.GetProperty("match").GetString()!)!.Categories];
            foreach (JsonProperty setting in settings.EnumerateObject())
            {
                AssertKnown(setting.Value, typeof(SettingFacts));
                Assert.Contains(setting.Name.Split('/')[0], categories);
                // The players' mods own their descriptions: ours never copies one (ADR-021).
                Assert.False(setting.Value.TryGetProperty("descriptionFr", out _), setting.Name);
            }
        }
    }

    [Fact]
    public void TheEmbeddedFilesValuesHoldTogether()
    {
        foreach (CompletedMod mod in CompletingFile.Embedded().Mods)
        {
            foreach ((string id, SettingFacts facts) in mod.Settings)
            {
                Assert.True((facts.Min ?? double.NegativeInfinity) < (facts.Max ?? double.PositiveInfinity), $"{id}: bounds");
                Assert.True(facts.Step is null or > 0, $"{id}: step");
                Assert.True(facts.Kind is null or "key" or "keys" or "button", $"{id}: kind");
                Assert.True(facts.ChoicesFr is null || facts.ChoicesFr.Count == facts.Choices?.Count, $"{id}: French choices");
            }
        }
    }

    [Fact]
    public void EveryShownSettingOfAnotherAuthorHasAFrenchNameOfItsOwn()
    {
        // Ours name theirs in their tags (ADR-020).
        foreach (CompletedMod mod in CompletingFile.Embedded().Mods.Where(mod => mod.Author != "JordanOlivet"))
        {
            string?[] names = [.. mod.Settings.Values.Where(facts => facts.Hidden != true).Select(facts => facts.NameFr)];
            Assert.DoesNotContain(names, string.IsNullOrWhiteSpace);
            Assert.Equal(names.Length, names.Distinct().Count());
        }
    }

    private static void AssertKnown(JsonElement element, Type type)
    {
        string[] known = [.. type.GetProperties().Select(property => JsonNamingPolicy.CamelCase.ConvertName(property.Name))];
        Assert.All(element.EnumerateObject(), field => Assert.Contains(field.Name, known));
    }
}

public class PendingSavesTests
{
    [Fact]
    public void WritesAFileOnceASecondAfterItsLastChange()
    {
        var file = new FakeFile();
        var saves = new PendingSaves((_, _) => { });

        saves.Changed(file, 0);
        saves.Changed(file, 0.8);
        saves.Tick(1.2);
        Assert.Equal(0, file.Saves);
        saves.Tick(1.8);
        saves.Tick(5);
        Assert.Equal(1, file.Saves);
    }

    [Fact]
    public void TriesALockedFileAgainWhenThePanelClosesAndTheGameQuits()
    {
        FakeFile file = new() { Locked = true };
        var failures = new List<string>();
        var saves = new PendingSaves((name, _) => failures.Add(name));
        saves.Changed(file, 0);
        saves.Tick(2);
        saves.Tick(3);
        Assert.Single(failures);
        saves.Flush();
        Assert.Equal(2, failures.Count);

        file.Locked = false;
        saves.Flush();
        saves.Flush();
        Assert.Equal(1, file.Saves);
    }

    [Fact]
    public void WritesEveryFileWhenThePanelClosesAndReportsTheOneItCannot()
    {
        FakeFile locked = new("locked.cfg") { Locked = true }, free = new();
        var failures = new List<string>();
        var saves = new PendingSaves((name, _) => failures.Add(name));
        saves.Changed(locked, 0);
        saves.Changed(free, 0);

        saves.Flush();

        Assert.Equal(1, free.Saves);
        Assert.Equal(["locked.cfg"], failures);
    }
}
