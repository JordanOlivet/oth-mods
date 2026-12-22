using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class KeyCombinationTests
{
    [Theory]
    [InlineData("F8", "F8")]
    [InlineData("shift + f2", "Shift+F2")]
    [InlineData("Alt+Ctrl+X", "Ctrl+Alt+X")]
    [InlineData("Digit1", "Digit1")]
    [InlineData("LeftShift", "LeftShift")]
    [InlineData("", null)]
    [InlineData("None", null)]
    [InlineData("Shift+", null)]
    [InlineData("Win+X", null)]
    [InlineData("12", null)]
    public void ReadsWhatTheModsWrite(string text, string? expected) => Assert.Equal(expected, KeyCombination.Parse(text)?.ToString());
}

public class TagReaderTests
{
    // Another assembly's tag: only the names are shared.
    private sealed class ModSettingTag
    {
#pragma warning disable CA1051, CS0649 // Public fields are the tag's contract (ADR-020).
        public string? NameFr;
        public bool Advanced;
        public double Min = double.NaN;
        public double Max = double.NaN;
        public string[]? Choices;
        public string[]? Where;
        public int Kind;
#pragma warning restore CA1051, CS0649
    }

    [Fact]
    public void ReadsTheFieldsByNameAndReportsAWrongType()
    {
        var warnings = new List<string>();
        var tag = new ModSettingTag { NameFr = "Taille", Advanced = true, Max = 3, Choices = ["a"], Where = ["map"], Kind = 4 };

        SettingFacts facts = TagReader.Read(["other", null, tag], warnings.Add);

        Assert.Equal("Taille", facts.NameFr);
        Assert.True(facts.Advanced);
        Assert.Null(facts.Min);
        Assert.Equal(3, facts.Max);
        Assert.Equal(["a"], facts.Choices);
        Assert.Equal(["map"], facts.Where);
        Assert.Null(facts.Kind);
        Assert.Null(facts.Hidden);
        Assert.Contains("Kind is a Int32", Assert.Single(warnings));
    }

    [Fact]
    public void TheTagOurModsUseHasTheFieldsThePanelReads()
    {
        string[] fields = [.. typeof(OTH.Settings.ModSettingTag).GetFields().Select(field => field.Name).Order()];

        Assert.Equal(typeof(SettingFacts).GetProperties().Select(property => property.Name).Order(), fields);
    }

    [Fact]
    public void FindsNothingWithoutATag() => Assert.Same(SettingFacts.None, TagReader.Read(["other"], _ => { }));

    [Fact]
    public void LetsTheModWinOverTheCompletingFileWithItsTranslationsKeptTogether()
    {
        var mod = new SettingFacts { Name = "Size", Choices = ["a", "b"] };
        var file = new SettingFacts { Name = "Taille?", NameFr = "Longueur", Choices = ["x"], ChoicesFr = ["y"], Where = ["garage"], Min = 1 };

        SettingFacts facts = mod.CompletedBy(file);

        Assert.Equal("Size", facts.Name);
        Assert.Null(facts.NameFr);
        Assert.Equal(["a", "b"], facts.Choices);
        Assert.Null(facts.ChoicesFr);
        Assert.Equal(1, facts.Min);
        Assert.Equal(["garage"], facts.Where);
    }
}
