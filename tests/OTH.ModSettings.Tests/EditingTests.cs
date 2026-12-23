using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

/// <summary>Typing, resetting, going back and the mouse, on the panel's state.</summary>
public class EditingTests
{
    private readonly FakeEntry volume = new("S/Volume", 0.123456) { Range = (0, 1), DefaultValue = 0.5 };
    private readonly FakeEntry greeting = new("S/Greeting", "Hello");
    private readonly FakeEntry on = new("S/On", true) { DefaultValue = false };
    private readonly FakeEntry key = new("S/OpenKey", "F2") { DefaultValue = "F1" };
    private readonly PanelState state = new();

    public EditingTests()
    {
        state.Open([Make.Page("A", volume, greeting, on, key), Make.Page("B", new FakeEntry("B/X", 1))], Make.English);
    }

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
            state.Typing!.Add(character);
        }
    }

    private static PanelHit Value(int row, double fraction = 0) => new(HitZone.Value, row, fraction);

    [Fact]
    public void TypesANumberOverTheOldOneAndKeepsItInTheBounds()
    {
        Do(PanelAction.Accept, PanelAction.Accept);
        Type("a0,x25");
        Assert.Equal("0,25|", state.Typing!.Shown(10));

        Assert.Equal(0.25, Do(PanelAction.Accept).Changed!.Single().Value);
        Assert.Null(state.Typing);

        Do(PanelAction.Accept);
        Type("7");
        Do(PanelAction.Accept);
        Assert.Equal(1.0, volume.Value);
    }

    [Fact]
    public void KeepsANumberWholeWhenItsTextIsNotEdited()
    {
        Do(PanelAction.Accept, PanelAction.Accept);

        Assert.Null(Do(PanelAction.Accept).Changed);
        Assert.Equal(0.123456, volume.Value);
        Assert.Null(state.Typing);
    }

    [Fact]
    public void HoldsAValueThatIsNoNumberUntilCorrectedOrDropped()
    {
        Do(PanelAction.Accept, PanelAction.Accept);
        Type("--");

        Assert.True(Do(PanelAction.Accept).Redraw);
        Assert.True(state.Typing!.Refused);
        Assert.True(state.Typing.Erase());
        Assert.False(state.Typing.Refused);

        Do(PanelAction.Back);
        Assert.Null(state.Typing);
        Assert.Equal(PanelColumn.Settings, state.Column);
        Assert.Equal(0.123456, volume.Value);
    }

    [Fact]
    public void TypesAfterTheTextAlreadyThereAndCanEmptyIt()
    {
        Do(PanelAction.Accept, PanelAction.Down, PanelAction.Accept);
        Type("\r you");
        Assert.Equal("…you|", state.Typing!.Shown(4));
        Do(PanelAction.Accept);
        Assert.Equal("Hello you", greeting.Value);

        Do(PanelAction.Accept);
        while (state.Typing!.Erase())
        {
        }

        Do(PanelAction.Accept);
        Assert.Equal("", greeting.Value);
    }

    [Fact]
    public void BlocksTheMovesAndTheMouseWhileTyping()
    {
        Do(PanelAction.Accept, PanelAction.Accept);

        Assert.False(Do(PanelAction.Down).Redraw);
        Assert.False(Do(PanelAction.NextMod).Redraw);
        Assert.False(state.Click(Value(1)).Redraw);
        Assert.False(state.Point(Value(1)).Redraw);
        Assert.Equal(0, state.RowIndex);
        Assert.NotNull(state.Typing);
    }

    [Fact]
    public void ResetsASettingAndGoesBackToTheValueFromBefore()
    {
        Do(PanelAction.Accept);
        Assert.Equal(0.5, Do(PanelAction.Reset).Changed!.Single().Value);
        Assert.Null(Do(PanelAction.Reset).Changed);
        Assert.Equal(0.123456, Do(PanelAction.Restore).Changed!.Single().Value);
        Assert.Null(Do(PanelAction.Restore).Changed);
    }

    [Fact]
    public void ResetsTheWholeModWithoutItsKeysOnceConfirmed()
    {
        Do(PanelAction.Reset);
        Assert.NotNull(state.Question);
        Assert.Equal(2, state.ResetByMod.Count);
        Assert.False(Do(PanelAction.Down).Redraw);
        Do(PanelAction.Back);
        Assert.Equal(true, on.Value);

        Assert.Equal(2, Do(PanelAction.Reset, PanelAction.Accept).Changed!.Count);
        Assert.Equal(false, on.Value);
        Assert.Equal(0.5, volume.Value);
        Assert.Equal("F2", key.Value);

        // Nothing is left to reset.
        Assert.False(Do(PanelAction.Reset).Redraw);
        Assert.Null(state.Question);
    }

    [Fact]
    public void LeavesAReadOnlyValueAsItIs()
    {
        var odd = new FakeEntry("M/Odd", new System.Version(1, 0)) { DefaultValue = new System.Version(2, 0) };
        Assert.False(Make.Setting(odd).ResetToDefault());
        Assert.False(Make.Setting(odd).ResetWithMod);
    }

    [Fact]
    public void SelectsTheSettingUnderTheMouseAndAModOnAClickOnly()
    {
        // The views are above the two mods.
        int first = state.ModIndex;
        Assert.True(state.Point(new PanelHit(HitZone.Mod, first + 1)).Redraw);
        Assert.False(state.Point(new PanelHit(HitZone.Mod, first + 1)).Redraw);
        Assert.Equal((first + 1, "A"), (state.HoveredMod, state.Mod!.Id));
        Assert.True(state.Point(new PanelHit(HitZone.Label, 2)).Redraw);
        Assert.Equal((PanelColumn.Settings, 2, -1), (state.Column, state.RowIndex, state.HoveredMod));
        Assert.False(state.Point(new PanelHit(HitZone.Label, 2)).Redraw);
        Assert.False(state.Point(new PanelHit(HitZone.Label, 9)).Redraw);

        // From its settings, a click on the mod already shown goes back to the list.
        Assert.True(state.Click(new PanelHit(HitZone.Mod, first)).Redraw);
        Assert.Equal(("A", PanelColumn.Mods), (state.Mod!.Id, state.Column));
        Assert.True(state.Click(new PanelHit(HitZone.Mod, first + 1)).Redraw);
        Assert.Equal(("B", PanelColumn.Mods), (state.Mod!.Id, state.Column));
        Assert.False(state.Click(new PanelHit(HitZone.Mod, state.Mods.Count)).Redraw);
    }

    [Fact]
    public void HoldsOnlyTheBarThatWasClicked()
    {
        state.Click(Value(0));
        Assert.True(state.HoldsBar(Value(0)));
        // Below a short list, or on a heading: the bar selected before is not held.
        state.Click(Value(12));
        Assert.False(state.HoldsBar(Value(12)));
        state.Click(Value(2));
        Assert.False(state.HoldsBar(Value(2)));
    }

    [Fact]
    public void ChangesTheValueUnderTheClick()
    {
        Assert.Equal(0.3, (double)state.Click(Value(0, 0.301)).Changed!.Single().Value!, 9);
        Assert.Equal(1.0, state.Slide(1).Changed!.Single().Value);
        Assert.Equal(0.95, (double)state.Click(new PanelHit(HitZone.LeftArrow, 0)).Changed!.Single().Value!, 9);
        Assert.Equal(1.0, state.Click(new PanelHit(HitZone.RightArrow, 0)).Changed!.Single().Value);
        Assert.Equal(false, state.Click(Value(2)).Changed!.Single().Value);
        Assert.Null(state.Click(new PanelHit(HitZone.Label, 2)).Changed);

        state.Click(Value(1));
        Assert.Same(state.SelectedRow!.Setting, state.Typing!.Setting);
    }

    [Fact]
    public void FindsTheLineAndItsPartUnderAPoint()
    {
        static PanelHit At(double x, double slot) => PanelGeometry.At(x, PanelGeometry.Top + (slot * PanelGeometry.RowPitch) + 5, 3, 6);
        const double Row = PanelGeometry.SettingsX;
        const double Bar = Row + PanelGeometry.ValueX + PanelGeometry.BarInset;
        const double BarWidth = PanelGeometry.ValueWidth - (2 * PanelGeometry.BarInset);

        Assert.Equal(new PanelHit(HitZone.Mod, 5), At(PanelGeometry.ModsX + 1, 2));
        Assert.Equal((HitZone.Label, 6), (At(Row + 1, 0).Zone, At(Row + 1, 0).Index));
        Assert.Equal(HitZone.LeftArrow, At(Bar - 1, 0).Zone);
        Assert.Equal(new PanelHit(HitZone.Value, 7, 0.5), At(Bar + (BarWidth / 2), 1));
        Assert.Equal(HitZone.RightArrow, At(Bar + BarWidth + 1, 0).Zone);
        Assert.Equal(1, PanelGeometry.FractionAt(Bar + BarWidth + 500));

        // Between the columns, above and below the lists, and in the gap between two rows.
        Assert.Equal(HitZone.None, At(PanelGeometry.ModsX + PanelGeometry.ModsWidth + 2, 0).Zone);
        Assert.Equal(HitZone.None, At(Row + 1, -1).Zone);
        Assert.Equal(HitZone.None, At(Row + 1, PanelGeometry.SettingSlots).Zone);
        Assert.Equal(HitZone.None, PanelGeometry.At(Row + 1, PanelGeometry.Top + PanelGeometry.RowHeight + 1, 0, 0).Zone);
    }
}
