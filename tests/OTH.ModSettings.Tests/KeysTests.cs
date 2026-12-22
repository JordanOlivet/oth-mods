using System.Linq;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

/// <summary>The Keys view, a key waited for, the other uses of a key and how it is named.</summary>
public class KeysTests
{
    private enum Key
    {
        None,
        F1,
        F2,
    }

    private static readonly SettingFacts Combination = new() { Kind = "keys", CanBeEmpty = true };
    private static readonly SettingFacts Button = new() { Kind = "button" };

    private readonly FakeEntry toggle = new("A/ToggleKey", "Shift+F2") { Tag = Combination };
    private readonly FakeEntry travel = new("B/Key", "X") { DefaultValue = "T" };
    private readonly FakeEntry old = new("B/OldKey", Key.F2) { DefaultValue = Key.F1 };
    private readonly FakeEntry tab = new("B/Tab", "R3") { Tag = Button };
    private readonly PanelState state = new();

    public KeysTests()
    {
        KeyUse horn = new("the game", "Driving/Horn", KeyCombination.Parse("X")!, true);
        state.Open([Make.Page("A", toggle, new FakeEntry("A/On", true)), Make.Page("B", travel, old, tab), Make.Page("C")], Make.English, [horn]);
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

    // From the first mod, the Keys view is above; its first row is A's key.
    private void EnterKeys(int down = 0)
    {
        Do(PanelAction.Up, PanelAction.Accept);
        for (int step = 0; step < down; step++)
        {
            Do(PanelAction.Down);
        }
    }

    private Setting Selected => state.SelectedRow!.Setting!;

    [Fact]
    public void GathersTheKeysOfEveryModAboveThemAndOpensOnTheFirstMod()
    {
        Assert.Equal("A", state.Mod!.Id);
        Do(PanelAction.Up);
        Assert.Equal("Keys", state.Mod.Name);
        Assert.Equal("A|Toggle key|B|Key|Old key|Tab|Reset these keys", string.Join('|', state.Rows.Select(row => row.Text)));
        Do(PanelAction.Accept);
        Assert.Equal("A", state.OwnerOf(Selected));

        state.Open([Make.Page("C")], Make.English);
        Assert.Equal(["C"], state.Mods.Select(mod => mod.Id));
    }

    [Fact]
    public void TakesTheNextKeyWithItsModifiersWhereTheModKnowsThem()
    {
        EnterKeys();
        Do(PanelAction.Accept);
        Assert.Same(Selected, state.Capturing);
        Assert.False(Do(PanelAction.Down).Redraw);
        state.Capture(KeyCombination.Parse("Ctrl+F5")!);
        Assert.Equal("Ctrl+F5", toggle.Value);
        Assert.Null(state.Capturing);
        Assert.Null(state.Capture(KeyCombination.Parse("F6")!).Changed);

        // A single key alone, in the entry's own type.
        Do(PanelAction.Down, PanelAction.Accept);
        state.Capture(KeyCombination.Parse("Ctrl+F5")!);
        Assert.Equal("F5", travel.Value);
        Do(PanelAction.Down, PanelAction.Accept);
        Assert.Same(Selected, state.Capture(KeyCombination.Parse("F1")!).Changed!.Single());
        Assert.Equal(Key.F1, old.Value);
    }

    [Fact]
    public void CancelsOrClearsTheKeyOnlyWhereTheModUnderstandsNone()
    {
        EnterKeys();
        Do(PanelAction.Accept, PanelAction.Back);
        Assert.Equal(("Shift+F2", PanelColumn.Settings), (toggle.Value, state.Column));

        Do(PanelAction.Accept, PanelAction.Reset);
        Assert.Equal("", toggle.Value);
        Assert.Equal("None", Selected.ValueText);

        Do(PanelAction.Down, PanelAction.Accept);
        Assert.False(Do(PanelAction.Reset).Redraw);
        Assert.NotNull(state.Capturing);
        Assert.Equal("X", travel.Value);
    }

    [Fact]
    public void TakesAPadButtonAndNamesItOnThePlayersPad()
    {
        EnterKeys(3);
        Assert.Equal("R3", Selected.ValueText);
        Do(PanelAction.Accept);
        state.CaptureButton("buttonSouth");

        Assert.Equal("buttonSouth", tab.Value);
        Assert.Equal("A", Selected.ValueText);
        Assert.Equal("Cross", new ControlLabels(playStation: true).OfButton("buttonSouth"));
        Assert.Equal("other", new ControlLabels().OfButton("other"));
    }

    [Fact]
    public void ResetsTheKeysOfOneModOnceConfirmed()
    {
        EnterKeys(4);
        Assert.Equal(RowKind.KeysReset, state.SelectedRow!.Kind);
        Do(PanelAction.Accept);
        Assert.Equal("Reset the keys of B?", state.Question!.Title);
        Assert.Equal(2, Do(PanelAction.Accept).Changed!.Count);
        Assert.Equal(("T", Key.F1, "Shift+F2"), (travel.Value, old.Value, toggle.Value));
        Assert.False(Do(PanelAction.Accept).Redraw);
    }

    [Fact]
    public void NamesTheOtherUsesOfAKey()
    {
        EnterKeys();
        // F2 alone in B fires with Shift held too.
        Assert.Equal(["B (Old key)"], state.OtherUses(Selected));
        Do(PanelAction.Down);
        Assert.Equal(["the game (Driving/Horn)"], state.OtherUses(Selected));
        Do(PanelAction.Down, PanelAction.Down);
        Assert.Empty(state.OtherUses(Selected));
    }

    [Theory]
    [InlineData("F2", true, "F2", true, true)]
    [InlineData("F2", false, "Shift+F2", false, false)]
    [InlineData("F2", true, "Shift+F2", false, true)]
    [InlineData("Shift+F2", false, "F2", true, true)]
    [InlineData("Ctrl+F2", false, "Shift+F2", false, false)]
    [InlineData("F2", true, "F3", true, false)]
    public void MeetsAnotherUseWhenOnePressFiresBoth(string keys, bool ignores, string other, bool otherIgnores, bool expected) =>
        Assert.Equal(expected, new KeyUse("", "", KeyCombination.Parse(keys)!, ignores).Meets(new KeyUse("", "", KeyCombination.Parse(other)!, otherIgnores)));

    [Theory]
    [InlineData("Ctrl+Shift+A", "Ctrl+Maj+Q")]
    [InlineData("Digit1", "&")]
    [InlineData("Digit2", "2")]
    [InlineData("Numpad1", "Num 1")]
    [InlineData("Space", "Espace")]
    [InlineData("F9", "F9")]
    public void NamesAKeyAsPrintedOnThePlayersKeyboard(string keys, string expected)
    {
        var labels = new ControlLabels(key => key switch { "A" => "q", "Digit1" or "Numpad1" => "&", "Space" => " ", "F9" => "F9", _ => null });

        Assert.Equal(expected, labels.Of(KeyCombination.Parse(keys)!, french: true));
    }

    [Fact]
    public void HintsAtWhatEndsTheWait()
    {
        string Shown(bool pad) => string.Join('|', Hints.For(state, pad, Make.English).Select(hint => hint.Caps[0].Text + " " + hint.Label));

        EnterKeys();
        Do(PanelAction.Accept);
        Assert.Equal("X No key|B Cancel", Shown(pad: true));
        Do(PanelAction.Back, PanelAction.Down);
        Assert.StartsWith("A Choose|X Default", Shown(pad: true), System.StringComparison.Ordinal);
        Do(PanelAction.Down, PanelAction.Down, PanelAction.Accept);
        Assert.Equal("Esc Cancel", Shown(pad: true));
    }
}
