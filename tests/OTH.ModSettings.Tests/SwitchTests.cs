using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class SwitchTests
{
    private readonly FakeModFile file = new();
    private readonly FakeModFile car = new();
    private readonly PanelState state = new();

    private static ModPage With(ModPage page, FakeModFile? file, bool disabled = false, params string[] needs) =>
        page with { File = file, Disabled = disabled, Needs = needs, Assembly = page.Id + ".Dll" };

    private void Open(params ModPage[] pages) => state.Open(pages, Make.English);

    private PanelEffect Do(params PanelAction[] actions) => actions.Select(state.Apply).ToList()[^1];

    private void OpenWithACar(string need, FakeModFile? carFile = null)
    {
        Open(With(Make.Page("core"), file), With(Make.Page("Car"), carFile ?? car, false, "mscorlib", need));
        Do(PanelAction.Accept);
    }

    [Fact]
    public void ShowsTheSwitchFirstAndStartsOnTheFirstSetting()
    {
        Open(With(Make.Page("A", new FakeEntry("X/On", true)), file), With(Make.Page("B"), car), Make.Page("C"));
        Assert.Equal("Mod enabled|On", string.Join('|', state.Rows.Select(row => row.Text)));
        Assert.Equal("On", state.SelectedRow!.Text);

        Do(PanelAction.Down);
        Assert.Equal(RowKind.Switch, state.SelectedRow!.Kind);
        Do(PanelAction.Down);
        Assert.Empty(state.Rows);
    }

    [Fact]
    public void TurnsAModOffAndOnAgain()
    {
        Open(With(Make.Page("A"), file));

        Assert.True(Do(PanelAction.Accept, PanelAction.Accept).Redraw);
        Assert.False(file.Enabled);
        Assert.False(Do(PanelAction.Left).Redraw);
        Assert.True(Do(PanelAction.Right).Redraw);
        Assert.True(file.Enabled);
        Assert.False(Do(PanelAction.Right).Redraw);
        Do(PanelAction.Left);
        Assert.False(file.Enabled);
        // The resets are the settings'.
        Assert.False(Do(PanelAction.Reset).Redraw);
        Assert.False(Do(PanelAction.Restore).Redraw);
        Assert.False(file.Enabled);
    }

    [Fact]
    public void SaysWhatTheNextStartChanges()
    {
        ModPage on = With(Make.Page("A"), file), off = With(Make.Page("B"), new FakeModFile(false), disabled: true);
        Assert.Null(Make.English.StateOf(on));
        Assert.Null(Make.English.StateOf(Make.Page("C")));
        Assert.Equal("off", Make.English.StateOf(off));

        file.TrySetEnabled(false);
        off.File!.TrySetEnabled(true);

        Assert.Equal("désactivé au prochain démarrage", Make.French.StateOf(on));
        Assert.Equal("activé au prochain démarrage", Make.French.StateOf(off));
    }

    [Theory]
    [InlineData("core")]
    [InlineData("core.Dll")]
    public void AsksBeforeItTurnsOffAModAnotherNeeds(string need)
    {
        OpenWithACar(need);

        Do(PanelAction.Accept);
        Assert.Equal("Turn off core?", state.Question!.Title);
        Assert.Equal("Car needs it and will not work without it.", state.Question.Detail);
        Assert.True(file.Enabled);
        Do(PanelAction.Back);
        Assert.Null(state.Question);
        Assert.True(file.Enabled);

        Do(PanelAction.Left, PanelAction.Accept);
        Assert.Null(state.Question);
        Assert.False(file.Enabled);
        // Turned on again, nothing is asked.
        Do(PanelAction.Accept);
        Assert.True(file.Enabled);
    }

    [Fact]
    public void AsksNothingForAModThatIsOff()
    {
        car.TrySetEnabled(false);
        OpenWithACar("core");
        Do(PanelAction.Accept);
        Assert.False(file.Enabled);
    }

    [Fact]
    public void AsksNothingForAModOfTheSameDll()
    {
        OpenWithACar("core", file);
        Do(PanelAction.Accept);
        Assert.Null(state.Question);
        Assert.False(file.Enabled);
    }

    [Fact]
    public void AsksThenTurnsOnWhatAModNeedsFirst()
    {
        FakeModFile[] files = [new(false), new(false), new(false)];
        Open(
            With(Make.Page("Car"), files[0], true, "mscorlib", "wheels", "core.Dll"), With(Make.Page("wheels"), files[1], true, "core"),
            With(Make.Page("core"), files[2], true, "Car"));
        Do(PanelAction.Accept, PanelAction.Accept);
        Assert.Equal("Turn on Car?", state.Question!.Title);
        Assert.Equal("It needs core, wheels, which are off: confirming turns them all on.", state.Question.Detail);
        Assert.All(files, other => Assert.False(other.Enabled));

        // What it needs cannot be turned on: neither is the mod.
        files[1].Locked = true;
        Do(PanelAction.Accept);
        Assert.True(state.SwitchFailed);
        Assert.Equal([false, false, true], files.Select(other => other.Enabled));

        files[1].Locked = false;
        Do(PanelAction.Accept, PanelAction.Accept);
        Assert.All(files, other => Assert.True(other.Enabled));
    }

    [Fact]
    public void TurnsOnTwoNeededModsOfOneDll()
    {
        FakeModFile car = new(false), shared = new(false);
        Open(With(Make.Page("Car"), car, true, "one", "two"), With(Make.Page("one"), shared, true), With(Make.Page("two"), shared, true));
        Do(PanelAction.Accept, PanelAction.Accept);
        Do(PanelAction.Accept);

        Assert.False(state.SwitchFailed);
        Assert.True(car.Enabled && shared.Enabled);
    }

    [Fact]
    public void AsksNothingWhenWhatAModNeedsIsOnOrInItsDll()
    {
        // An old copy that is off beside the one that runs.
        car.TrySetEnabled(false);
        Open(
            With(Make.Page("Car"), car, true, "core", "twin", "unknown"), With(Make.Page("core"), new FakeModFile(false), true),
            With(Make.Page("core"), file), With(Make.Page("twin"), car, true));
        Do(PanelAction.Accept, PanelAction.Accept);

        Assert.Null(state.Question);
        Assert.True(car.Enabled);
    }

    [Fact]
    public void SaysThatTheFileCouldNotBeRenamedUntilTheNextAction()
    {
        file.Locked = true;
        Open(With(Make.Page("A"), file));

        Assert.True(Do(PanelAction.Accept, PanelAction.Accept).Redraw);
        Assert.True(state.SwitchFailed);
        Assert.True(state.Mod!.StartsNext);

        Do(PanelAction.Right);
        Assert.False(state.SwitchFailed);
    }

    [Fact]
    public void TheMouseTurnsItOnItsValueAndArrowsNotOnItsName()
    {
        Open(With(Make.Page("A"), file));

        state.Click(new PanelHit(HitZone.Label, 0));
        Assert.True(file.Enabled);
        Assert.Equal(PanelColumn.Settings, state.Column);
        state.Click(new PanelHit(HitZone.Value, 0, 0.5));
        Assert.False(file.Enabled);
        state.Click(new PanelHit(HitZone.RightArrow, 0));
        Assert.True(file.Enabled);
        state.Click(new PanelHit(HitZone.LeftArrow, 0));
        Assert.False(file.Enabled);
    }

    [Fact]
    public void OffersToChangeItWithLeftAndRight()
    {
        Open(With(Make.Page("A"), file));
        Do(PanelAction.Accept);

        Assert.Equal("Change|Other mod|Back", string.Join('|', Hints.For(state, true, Make.English).Select(hint => hint.Label)));
    }

    [Fact]
    public void GivesNoSwitchToThePanelNorToMelonBridge()
    {
        LoadedMod[] mods = [Loaded("oth.modsettings"), Loaded("melonbridge"), Loaded("Elevation")];

        List<ModPage> pages = ModCatalog.Build(mods, new Dictionary<string, IReadOnlyList<IEntry>>(), [], CompletingFile.Parse("[]"), Make.English);

        ModPage only = Assert.Single(pages, page => page.File is not null);
        Assert.Equal(("Elevation", "x", "a"), (only.Id, only.Needs.Single(), only.Assembly));

        LoadedMod Loaded(string id) => new(id, id, "1", null) { File = file, Needs = ["x"], Assembly = "a" };
    }
}
