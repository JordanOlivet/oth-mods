using System;
using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class SettingTests
{
    private enum Look
    {
        Light,
        VeryWet,
    }

    [Flags]
    private enum Channels
    {
        None = 0,
        Info = 1,
        Warn = 2,
    }

    // Stands for Unity's: the type's name is what tells.
    private enum Key
    {
        None,
        F7,
    }

    [Theory]
    [InlineData("M/Enabled", true, SettingKind.Toggle)]
    [InlineData("M/Size", 1.5f, SettingKind.Number)]
    [InlineData("M/Count", 3, SettingKind.Number)]
    [InlineData("M/Look", Look.Light, SettingKind.Choice)]
    [InlineData("M/Channels", Channels.Info, SettingKind.ReadOnly)]
    [InlineData("M/OpenKey", Key.F7, SettingKind.Key)]
    [InlineData("M/OpenKey", "F7", SettingKind.Key)]
    [InlineData("M/OpenKey", "sesame", SettingKind.Text)]
    [InlineData("M/Skin", "", SettingKind.Text)]
    public void FindsTheKindFromTheDeclaration(string id, object value, object kind) =>
        Assert.Equal(kind, Make.Setting(new FakeEntry(id, value)).Kind);

    [Theory]
    [InlineData("key", SettingKind.Key)]
    [InlineData("keys", SettingKind.Key)]
    [InlineData("button", SettingKind.PadButton)]
    public void TakesTheKindTheFactsGiveAText(string said, object kind) =>
        Assert.Equal(kind, Make.Setting(new FakeEntry("M/PadTab", "selectButton"), new SettingFacts { Kind = said }).Kind);

    [Fact]
    public void ShowsATextWithKnownChoicesAsAList()
    {
        var entry = new FakeEntry("M/Units", "metric");
        Setting setting = Make.Setting(
            entry, new SettingFacts { Choices = ["Metric", "Imperial"], ChoicesFr = ["Métrique", "Impérial"] }, Make.French);

        Assert.Equal(SettingKind.Choice, setting.Kind);
        Assert.Equal("Métrique", setting.ValueText);
        Assert.True(setting.Move(1));
        Assert.Equal("Imperial", entry.Value);
        Assert.False(setting.Move(1));
        Assert.True(setting.Press());
        Assert.Equal("Metric", entry.Value);
    }

    [Fact]
    public void ShowsANumberWithKnownChoicesAsAListInItsType()
    {
        var entry = new FakeEntry("M/Resolution", 4096);
        Setting setting = Make.Setting(entry, new SettingFacts { Choices = ["1024", "2048", "4096", "8192"] });

        setting.Move(-1);

        Assert.Equal(2048, entry.Value);
    }

    [Fact]
    public void BringsAValueOutsideTheListBackToAnEnd()
    {
        var entry = new FakeEntry("M/Resolution", 5000);
        Setting setting = Make.Setting(entry, new SettingFacts { Choices = ["1024", "2048"] });

        Assert.Equal("5000", setting.ValueText);
        setting.Move(1);
        Assert.Equal(1024, entry.Value);
    }

    [Fact]
    public void KeepsTheModsBoundsOverTheCompletingFile()
    {
        var facts = new SettingFacts { Min = 0, Max = 100 };

        Assert.Equal((1.0, 5.0), Make.Setting(new FakeEntry("M/Size", 2f) { Range = (1, 5) }, facts).Range);
        Assert.Equal((0.0, 100.0), Make.Setting(new FakeEntry("M/Size", 2f), facts).Range);
        Assert.Null(Make.Setting(new FakeEntry("M/Size", 2f)).Range);
        Assert.Null(Make.Setting(new FakeEntry("M/Size", 2f), new SettingFacts { Min = 5, Max = 1 }).Range);
    }

    [Fact]
    public void MovesANumberInItsOwnType()
    {
        var entry = new FakeEntry("M/Size", 0.5f) { Range = (0, 1) };

        Make.Setting(entry).Move(1);

        Assert.Equal(0.55f, entry.Value);
    }

    [Fact]
    public void KnowsWhichWaysAValueCanStillGo()
    {
        static string Ways(object value, (double, double)? range = null, SettingFacts? facts = null)
        {
            Setting setting = Make.Setting(new FakeEntry("M/A", value) { Range = range }, facts);
            return (setting.CanMove(-1) ? "<" : "") + (setting.CanMove(1) ? ">" : "");
        }

        var units = new SettingFacts { Choices = ["Metric", "Imperial"] };
        Assert.Equal("<", Ways(true));
        Assert.Equal(">", Ways(false));
        Assert.Equal(">", Ways(0f, (0, 1)));
        Assert.Equal("<>", Ways(0.5f, (0, 1)));
        Assert.Equal("<", Ways(1f, (0, 1)));
        Assert.Equal("<>", Ways(0f));
        Assert.Equal(">", Ways("Metric", null, units));
        Assert.Equal("<", Ways("Imperial", null, units));
        Assert.Equal("<>", Ways("Leagues", null, units));
        Assert.Equal("", Ways("a text"));
    }

    [Fact]
    public void DoesNotTakeAnUnsignedNumberBelowZero()
    {
        var entry = new FakeEntry("M/Count", 0u);

        Assert.False(Make.Setting(entry).Move(-1));
        Assert.Equal(0u, entry.Value);
    }

    [Fact]
    public void SaysNothingChangedWhenTheModRefusesTheValue()
    {
        var entry = new FakeEntry("M/Count", 3) { Validator = _ => 3 };

        Assert.False(Make.Setting(entry).Move(1));
    }

    [Fact]
    public void GoesBackToTheValueFromBeforeAndToTheDefault()
    {
        var entry = new FakeEntry("M/Count", 3) { DefaultValue = 1 };
        Setting setting = Make.Setting(entry);

        setting.Move(1);
        setting.Move(1);
        Assert.True(setting.IsChanged);
        Assert.True(setting.RestoreBefore());
        Assert.Equal(3, entry.Value);
        Assert.False(setting.IsChanged);
        Assert.True(setting.ResetToDefault());
        Assert.Equal(1, entry.Value);
        Assert.True(setting.IsDefault);
    }

    [Theory]
    [InlineData("SunShadowResolution", "Sun shadow resolution")]
    [InlineData("LODBias", "LOD bias")]
    [InlineData("FogGrid12px", "Fog grid12px")]
    [InlineData("Guest range fix", "Guest range fix")]
    [InlineData("Enabled", "Enabled")]
    public void NamesASettingFromItsKey(string key, string expected) => Assert.Equal(expected, Setting.Humanize(key));

    [Fact]
    public void TakesTheModsNameThenTheCompletingFiles()
    {
        var facts = new SettingFacts { Name = "Ours", NameFr = "Le nôtre" };

        Assert.Equal("Theirs", Make.Setting(new FakeEntry("M/A", 1) { DisplayName = "Theirs" }, facts).Name);
        Assert.Equal("Ours", Make.Setting(new FakeEntry("M/A", 1) { DisplayName = "A" }, facts).Name);
        Assert.Equal("Le nôtre", Make.Setting(new FakeEntry("M/A", 1), facts, Make.French).Name);
    }

    [Fact]
    public void KnowsAKeyThatTakesModifiers()
    {
        Assert.True(Make.Setting(new FakeEntry("M/ToggleKey", "Shift+F2")).TakesModifiers);
        Assert.False(Make.Setting(new FakeEntry("M/ToggleKey", "F2")).TakesModifiers);
        Assert.True(Make.Setting(new FakeEntry("M/ToggleKey", "F2"), new SettingFacts { Kind = "keys" }).TakesModifiers);
        // Emptied by the player, its default still tells.
        Assert.True(Make.Setting(new FakeEntry("M/ToggleKey", "") { DefaultValue = "Shift+F2" }).TakesModifiers);
    }

    [Fact]
    public void ShowsAnEmptyKeyAsNone() =>
        Assert.Equal("Aucune", Make.Setting(new FakeEntry("M/ToggleKey", "") { DefaultValue = "F2" }, texts: Make.French).ValueText);

    [Fact]
    public void StopsAtItsOnlyBoundAndHasNoBar()
    {
        var entry = new FakeEntry("M/Distance", 5f);
        Setting distance = Make.Setting(entry, new SettingFacts { Min = 0, Step = 5 });

        Assert.Null(distance.Range);
        Assert.Null(distance.Fraction);
        Assert.True(distance.Move(-1));
        Assert.False(distance.CanMove(-1));
        Assert.False(distance.Move(-1));
        Assert.False(distance.SetNumber(-3));
        Assert.Equal(0f, entry.Value);
        Assert.True(distance.CanMove(1));
        Assert.True(distance.SetNumber(100000));
    }

    [Fact]
    public void IgnoresBoundsTheWrongWayRound()
    {
        Setting size = Make.Setting(new FakeEntry("M/Size", 2f), new SettingFacts { Min = 5, Max = 1, Step = 1 });

        Assert.True(size.Move(1));
        Assert.Equal(3f, size.Value);
    }
}
