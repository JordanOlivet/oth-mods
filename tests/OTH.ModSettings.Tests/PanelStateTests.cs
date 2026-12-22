using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class PanelStateTests
{
    private static readonly SettingFacts AdvancedFact = new() { Advanced = true };

    private readonly FakeEntry enabled = new("Card/Enabled", true);
    private readonly FakeEntry size = new("Keys/Size", 1) { Range = (0, 5) };
    private readonly PanelState state = new();

    public PanelStateTests()
    {
        Open();
    }

    private void Open() => state.Open(
        [Make.Page("A"), Make.Page("B", enabled, size, new FakeEntry("Keys/Log", false) { Tag = AdvancedFact }), Make.Page("C"), Make.Page("D", new FakeEntry("D/X", 1))],
        Make.English);

    private PanelEffect Do(params PanelAction[] actions)
    {
        PanelEffect effect = default;
        foreach (PanelAction action in actions)
        {
            effect = state.Apply(action);
        }

        return effect;
    }

    private string Rows() => string.Join('|', state.Rows.Select(row => row.Text));

    [Fact]
    public void WalksTheModsAndShowsTheSettingsOfTheSelectedOne()
    {
        Assert.False(Do(PanelAction.Up).Redraw);
        Assert.True(Do(PanelAction.Down).Redraw);

        Assert.Equal("B", state.Mod!.Id);
        Assert.Equal("Card|Enabled|Keys|Size|+ Advanced (1)", Rows());
        Assert.Equal(PanelColumn.Mods, state.Column);
    }

    [Fact]
    public void DoesNotEnterAModWithoutSettings()
    {
        Assert.False(Do(PanelAction.Right).Redraw);
        Assert.False(Do(PanelAction.Accept).Redraw);
        Assert.Equal(PanelColumn.Mods, state.Column);
    }

    [Fact]
    public void EntersWithRightAndChangesValuesWithLeftAndRight()
    {
        Do(PanelAction.Down, PanelAction.Right);
        Assert.Equal(PanelColumn.Settings, state.Column);
        Assert.Equal("Enabled", state.SelectedRow!.Text);

        // The heading between the two settings is passed over.
        PanelEffect effect = Do(PanelAction.Down, PanelAction.Right);

        Assert.Equal(2, size.Value);
        Assert.Equal("Keys/Size", effect.Changed!.Single().Id);
        Assert.Equal(1, Do(PanelAction.Left).Changed!.Single().Value);
    }

    [Fact]
    public void TogglesWithAccept()
    {
        Do(PanelAction.Down, PanelAction.Accept, PanelAction.Accept);

        Assert.Equal(false, enabled.Value);
    }

    [Fact]
    public void GoesBackToTheModsThenCloses()
    {
        Do(PanelAction.Down, PanelAction.Right);

        Assert.False(Do(PanelAction.Back).Close);
        Assert.Equal(PanelColumn.Mods, state.Column);
        Assert.True(Do(PanelAction.Back).Close);
    }

    [Fact]
    public void ChangesModFromTheSettingsOnlyAndPassesTheOnesWithoutSettings()
    {
        Assert.False(Do(PanelAction.NextMod).Redraw);
        Assert.Equal("A", state.Mod!.Id);

        Do(PanelAction.Down, PanelAction.Right, PanelAction.NextMod);
        Assert.Equal("D", state.Mod!.Id);
        Assert.Equal(PanelColumn.Settings, state.Column);
        Assert.False(Do(PanelAction.NextMod).Redraw);

        Do(PanelAction.PreviousMod);
        Assert.Equal("B", state.Mod!.Id);
        Assert.False(Do(PanelAction.PreviousMod).Redraw);
    }

    [Fact]
    public void UnfoldsTheAdvancedSettingsAndStaysOnTheFold()
    {
        Do(PanelAction.Down, PanelAction.Right, PanelAction.Down, PanelAction.Down);
        Assert.Equal(RowKind.AdvancedFold, state.SelectedRow!.Kind);

        Assert.True(Do(PanelAction.Accept).Redraw);
        Assert.Equal("Card|Enabled|Keys|Size|- Advanced (1)|Log", Rows());
        Assert.Equal(RowKind.AdvancedFold, state.SelectedRow!.Kind);
        Assert.False(Do(PanelAction.Right).Redraw);
        Do(PanelAction.Left);
        Assert.Equal("Card|Enabled|Keys|Size|+ Advanced (1)", Rows());
    }

    [Fact]
    public void OpensAgainWhereThePlayerWas()
    {
        Do(PanelAction.Down, PanelAction.Right, PanelAction.Down);

        Open();

        Assert.Equal("B", state.Mod!.Id);
        Assert.Equal("Size", state.SelectedRow!.Text);
        Assert.Equal(PanelColumn.Settings, state.Column);

        state.Open([Make.Page("A")], Make.English);
        Assert.Equal("A", state.Mod!.Id);
        Assert.Equal(PanelColumn.Mods, state.Column);
    }

    [Fact]
    public void TheWindowFollowsTheSelectionAndShowsTheHeadingAboveTheFirstRow()
    {
        var window = new ListWindow(3);

        window.Follow(4, 10, 1);
        Assert.Equal(2, window.First);
        window.Follow(3, 10, 1);
        Assert.Equal(2, window.First);
        window.Follow(9, 10, 1);
        Assert.Equal(7, window.First);
        window.Follow(1, 10, 1);
        Assert.Equal(0, window.First);
        window.Follow(-1, 0, -1);
        Assert.Equal(0, window.First);
    }

    [Fact]
    public void RepeatsAHeldDirectionAfterAWait()
    {
        var move = new HeldMove();

        Assert.Equal(PanelAction.Down, move.Update(0.1, -1, 0));
        Assert.Null(move.Update(0, -1, 0.3));
        Assert.Equal(PanelAction.Down, move.Update(0, -0.4, 0.41));
        Assert.Null(move.Update(0, -1, 0.45));
        Assert.Equal(PanelAction.Down, move.Update(0, -1, 0.51));
        Assert.Equal(PanelAction.Right, move.Update(1, 0, 0.52));
        Assert.Null(move.Update(0, 0, 0.6));
        // A push too weak for a press does nothing.
        Assert.Null(move.Update(0.4, 0, 2));
    }
}
