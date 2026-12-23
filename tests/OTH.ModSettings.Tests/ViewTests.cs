using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

/// <summary>The views above the mods, which gather settings of every mod.</summary>
public class ViewTests
{
    private readonly FakeEntry size = new("Card/Size", 2) { DefaultValue = 1 };
    private readonly FakeEntry key = new("Card/ToggleKey", "F3") { DefaultValue = "F2", Tag = new SettingFacts { Kind = "key" } };
    private readonly FakeEntry log = new("B/Log", true) { DefaultValue = false, Tag = new SettingFacts { Advanced = true } };
    private readonly PanelState state = new();

    public ViewTests()
    {
        Open();
    }

    private void Open(string favorites = "") => state.Open(
        [
            Make.Page("A", new FakeEntry("Card/On", true), size, key),
            Make.Page("B", log, new FakeEntry("B/Same", 1), new FakeEntry("B/Unknown", new object()) { DefaultValue = null }),
            Make.Page("C", new FakeEntry("C/On", true)),
        ],
        Make.English,
        favorites: Favorites.Parse(favorites));

    private PanelEffect Do(params PanelAction[] actions)
    {
        PanelEffect effect = default;
        foreach (PanelAction action in actions)
        {
            effect = state.Apply(action);
        }

        return effect;
    }

    private void Enter(ViewKind view)
    {
        while (state.Mod!.View?.Kind != view)
        {
            Assert.True(Do(PanelAction.Up).Redraw);
        }

        Do(PanelAction.Accept);
    }

    private string Rows() => string.Join('|', state.Rows.Select(row => row.Text));

    [Fact]
    public void GathersWhatDiffersFromItsDefaultByMod()
    {
        Enter(ViewKind.Modified);

        Assert.Equal("A|Size|Toggle key|B|Log", Rows());
        Assert.Equal((PanelColumn.Settings, "Size"), (state.Column, state.SelectedRow!.Text));
    }

    [Fact]
    public void KeepsASettingPutBackToItsDefaultUntilThePlayerComesBack()
    {
        Enter(ViewKind.Modified);
        Assert.Equal("Card/Size", Do(PanelAction.Reset).Changed!.Single().Id);
        Assert.Equal(1, size.Value);
        Assert.Equal("A|Size|Toggle key|B|Log", Rows());
        Do(PanelAction.Restore);
        Assert.Equal(2, size.Value);

        Do(PanelAction.Reset, PanelAction.Back, PanelAction.Down, PanelAction.Up);
        Assert.Equal("A|Toggle key|B|Log", Rows());
    }

    [Fact]
    public void ResetsNoSettingOfEveryModAtOnce()
    {
        Enter(ViewKind.Modified);

        Assert.False(Do(PanelAction.Back, PanelAction.Reset).Redraw);
        Assert.Null(state.Question);
        Assert.Equal(2, size.Value);
    }

    [Fact]
    public void AnEmptyViewIsShownButNotEnteredNorStoppedAt()
    {
        (size.Value, key.Value, log.Value) = (1, "F2", false);
        Open();
        Do(PanelAction.Accept, PanelAction.PreviousMod);
        Assert.Equal("*Keys", state.Mod!.Id);
        Assert.False(Do(PanelAction.PreviousMod).Redraw);

        Do(PanelAction.Back, PanelAction.Up);
        Assert.Equal("*Modified", state.Mod!.Id);
        Assert.Empty(state.Rows);
        Assert.False(Do(PanelAction.Accept).Redraw);
        Assert.Equal("Every setting is at its default", Make.English.EmptyOf(state.Mod, ""));
    }

    [Fact]
    public void MarksAFavoriteFromItsModAndShowsItInItsView()
    {
        Assert.False(Do(PanelAction.Favorite).FavoritesChanged);
        PanelEffect marked = Do(PanelAction.Accept, PanelAction.Down, PanelAction.Favorite);
        Assert.True(marked.FavoritesChanged);
        Assert.Null(marked.Changed);
        Assert.Equal([false, true, false], state.Rows.Select(state.IsFavorite));
        Assert.Equal("A/Card/Size", state.Favorites.ToString());

        Do(PanelAction.Back);
        Enter(ViewKind.Favorites);
        Assert.Equal("A|Size", Rows());

        // Taken off, it stays in reach until the player comes back.
        Do(PanelAction.Favorite);
        Assert.Equal("A|Size", Rows());
        Assert.False(state.IsFavorite(state.SelectedRow!));
        Do(PanelAction.Back, PanelAction.Down, PanelAction.Up);
        Assert.Empty(state.Rows);
        Assert.Equal("No favorite yet: mark a setting from its mod", Make.English.EmptyOf(state.Mod, ""));
    }

    [Fact]
    public void KeepsTheFavoritesOfAModThatIsOff()
    {
        Open("Gone/X/Y;C/C/On");
        Enter(ViewKind.Favorites);
        Assert.Equal("C|On", Rows());

        Do(PanelAction.Favorite);

        Assert.Equal("Gone/X/Y", state.Favorites.ToString());
    }

    [Fact]
    public void ReadsBackFavoritesWhoseNamesHoldTheSeparator()
    {
        ModPage page = Make.Page("50%3B;mod", new FakeEntry("A;B/C%", 1));
        Favorites favorites = Favorites.Parse(null);
        favorites.Toggle(page, page.Settings[0]);

        Favorites read = Favorites.Parse(favorites.ToString() + "; ;" + favorites);

        Assert.True(read.Contains(page, page.Settings[0]));
        Assert.Equal(1, read.Count);
    }

    [Fact]
    public void OpensAgainOnTheSettingOfTheView()
    {
        Enter(ViewKind.Modified);
        Do(PanelAction.Down);

        Open();

        Assert.Equal(("*Modified", "Toggle key"), (state.Mod!.Id, state.SelectedRow!.Text));
        Assert.Equal("A", state.OwnerOf(state.SelectedRow.Setting!));
    }
}
