using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

/// <summary>The search over the settings of every mod.</summary>
public class SearchTests
{
    private readonly ModPage shadows = new("Better Shadows", "Better Shadows", null, null, false,
    [
        Make.Setting(new FakeEntry("BetterShadows/SunShadowResolution", 1), new SettingFacts { NameFr = "Résolution du soleil" }, Make.French),
        Make.Setting(new FakeEntry("BetterShadows/Log", 1), new SettingFacts { Advanced = true }, Make.French),
    ]);

    private readonly ModPage card = Make.Page(
        "Card", new FakeEntry("CogMarker/Enabled", true) { Tag = new SettingFacts { SectionFr = "Repère" } }, new FakeEntry("CogMarker/Size", 1) { Description = "Beside the shadow" });

    private readonly PanelState state = new();

    public SearchTests()
    {
        Open();
    }

    private void Open() => state.Open([shadows, card], Make.English);

    private PanelEffect Do(params PanelAction[] actions)
    {
        PanelEffect effect = default;
        foreach (PanelAction action in actions)
        {
            effect = state.Apply(action);
        }

        return effect;
    }

    private void Type(string text)
    {
        foreach (char character in text)
        {
            Assert.True(state.Line!.Add(character));
            state.LineChanged();
        }
    }

    private string Rows() => string.Join('|', state.Rows.Select(row => row.Text));

    [Theory]
    [InlineData("", "")]
    [InlineData("  ", "")]
    [InlineData("RESOLUTION", "Better Shadows|Résolution du soleil")]
    [InlineData("soleil résol", "Better Shadows|Résolution du soleil")]
    [InlineData("sun", "Better Shadows|Résolution du soleil")]
    [InlineData("card size", "Card|Size")]
    [InlineData("repere", "Card|Enabled|Size")]
    [InlineData("cog marker", "Card|Enabled|Size")]
    [InlineData("shadow", "Better Shadows|Résolution du soleil|Log")]
    [InlineData("nothing", "")]
    public void FindsByEveryNameWhateverTheCaseAndTheAccents(string query, string expected)
    {
        Do(PanelAction.Search);
        Type(query);

        Assert.Equal(expected, Rows());
    }

    [Theory]
    [InlineData("ÉÀÇÔŒuvre", "eacooeuvre")]
    [InlineData("ÿŸ", "yy")]
    public void FoldsAccentsAndCapitals(string text, string expected) => Assert.Equal(expected, SettingSearch.Fold(text));

    [Fact]
    public void EntersTheResultsOnceKeptAndKeepsThemForTheNextOpening()
    {
        Do(PanelAction.Accept, PanelAction.Search);
        Assert.Equal((ViewKind.Search, PanelColumn.Mods), (state.Mod!.View!.Kind, state.Column));
        Type("size");
        Assert.False(Do(PanelAction.Down).Redraw);
        Do(PanelAction.Accept);
        Assert.Equal((PanelColumn.Settings, "Size", "size"), (state.Column, state.SelectedRow!.Text, state.Query));

        Assert.Equal("CogMarker/Size", Do(PanelAction.Right).Changed!.Single().Id);

        Open();
        Assert.Equal("Card|Size", Rows());
        Assert.Equal(PanelColumn.Settings, state.Column);
    }

    [Fact]
    public void GoesBackWhereThePlayerWasWhenDropped()
    {
        Do(PanelAction.Search);
        Type("size");
        Do(PanelAction.Accept, PanelAction.NextMod);
        // The view's own row is past: the mods below have settings, the views between have none.
        Assert.Equal("Better Shadows", state.Mod!.Id);
        Do(PanelAction.Search);
        Assert.Equal("size", state.Line!.Text);
        state.Line.Erase();
        Type("x");

        Do(PanelAction.Back);

        Assert.Equal(("Better Shadows", PanelColumn.Settings), (state.Mod!.Id, state.Column));
        Assert.Equal(("size", null), (state.Query, state.Line));
        Do(PanelAction.PreviousMod);
        Assert.Equal("Card|Size", Rows());
    }

    [Fact]
    public void ADroppedSearchLeavesAViewAsItWas()
    {
        Do(PanelAction.Accept, PanelAction.Right);
        while (state.Mod!.View?.Kind != ViewKind.Modified)
        {
            Do(PanelAction.PreviousMod);
        }

        // Its only setting is back at its default: made anew, the view would be empty.
        Do(PanelAction.Reset, PanelAction.Search, PanelAction.Back);

        Assert.Equal((PanelColumn.Settings, "Better Shadows|Résolution du soleil"), (state.Column, Rows()));
        Assert.Equal("BetterShadows/SunShadowResolution", Do(PanelAction.Right).Changed!.Single().Id);
    }

    [Fact]
    public void ADroppedSearchLeavesTheResultThePlayerWasOn()
    {
        Do(PanelAction.Search);
        Type("cog");
        Do(PanelAction.Accept, PanelAction.Down, PanelAction.Search);
        Type("x");

        Do(PanelAction.Back);

        Assert.Equal((PanelColumn.Settings, "Size"), (state.Column, state.SelectedRow!.Text));
        Open();
        Assert.Equal("Size", state.SelectedRow!.Text);
    }

    [Fact]
    public void StaysOnTheModsWhenNothingIsFound()
    {
        Do(PanelAction.Accept, PanelAction.Search);
        Type("nothing");
        Do(PanelAction.Accept);

        Assert.Equal(PanelColumn.Mods, state.Column);
        Assert.Equal("No setting has that name", Make.English.EmptyOf(state.Mod, state.Query));
        Assert.Equal("Type a part of a setting's name (F3)", Make.English.EmptyOf(state.Mod, " "));
    }

    [Fact]
    public void OnItsLineEnterTypesAndThePadGoesToTheResults()
    {
        Assert.Equal(PanelAction.Accept, state.FromKeyboard(PanelAction.Accept));
        // A click on the line types too.
        state.Click(new PanelHit(HitZone.Mod, 0));
        Assert.NotNull(state.Searching);
        Assert.Equal(PanelAction.Accept, state.FromKeyboard(PanelAction.Accept));
        Type("size");
        Do(PanelAction.Accept, PanelAction.Back);

        Assert.Equal(PanelAction.Search, state.FromKeyboard(PanelAction.Accept));
        Do(PanelAction.Accept);
        Assert.Equal(PanelColumn.Settings, state.Column);
        Assert.Equal(PanelAction.Accept, state.FromKeyboard(PanelAction.Accept));
    }

    [Fact]
    public void HintsAtTheSearchToTheKeyboardAlone()
    {
        string Shown(bool pad) => string.Join('|', Hints.For(state, pad, Make.English).Select(hint => hint.Caps[0].Text + " " + hint.Label));

        Assert.Equal("Enter Settings|F3 Search|Esc Close", Shown(pad: false));
        Do(PanelAction.Search);
        Type("size");
        Assert.Equal("Enter Confirm|Esc Cancel", Shown(pad: false));
        Do(PanelAction.Accept, PanelAction.Back);
        Assert.Equal("> Settings|Enter Search|Esc Close", Shown(pad: false));
        Assert.Equal("A Settings|B Close", Shown(pad: true));
    }
}
