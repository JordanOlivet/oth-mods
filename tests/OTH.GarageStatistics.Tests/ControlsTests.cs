using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>The card's controls without a device: setting names, key caps, tap and hold, the tab and the comparison.</summary>
public class ControlsTests
{
    private static readonly string[] Cars = ["Ding", "brick", "Bull"];

    [Theory]
    [InlineData(" Comma ", "Comma")]
    [InlineData("digit1", "digit1")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    [InlineData("C,V", null)]
    [InlineData("12", null)]
    [InlineData("-3", null)]
    [InlineData("+", null)]
    public void TakesAKeySettingThatCanNameAKey(string? text, string? expected) =>
        Assert.Equal(expected, ControlNames.KeyCandidate(text));

    [Theory]
    [InlineData("R3", "rightStickButton")]
    [InlineData("view", "selectButton")]
    [InlineData("Menu", "startButton")]
    [InlineData(" RightStickButton ", "rightStickButton")]
    [InlineData("dpadleft", "dpadLeft")]
    [InlineData("rightStick", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ResolvesAPadSettingThroughItsAliasOrItsName(string? text, string? expected) =>
        Assert.Equal(expected, ControlNames.PadControl(text));

    [Theory]
    [InlineData("rightStickButton", false, "R3")]
    [InlineData("selectButton", false, "View")]
    [InlineData("selectButton", true, "Share")]
    [InlineData("buttonSouth", true, "Cross")]
    [InlineData("dpadUp", true, "D-pad up")]
    public void NamesAPadButtonForItsFamily(string control, bool playStation, string expected) =>
        Assert.Equal(expected, ControlNames.PadButton(control, playStation));

    [Theory]
    [InlineData("rightStickButton", "RightStickPress")]
    [InlineData("selectButton", "SelectButton")]
    [InlineData("leftShoulder", "LeftShoulder")]
    public void NamesThePadButtonsSprite(string control, string expected) => Assert.Equal(expected, ControlNames.PadIcon(control));

    [Theory]
    [InlineData("C", "c", "C")]
    [InlineData("Q", "a", "A")]
    [InlineData("Comma", ",", ",")]
    [InlineData("Comma", null, ",")]
    [InlineData("Digit1", null, "1")]
    [InlineData("Numpad5", null, "Num 5")]
    [InlineData("NumpadEnter", "Enter", "Num Enter")]
    [InlineData("LeftShift", "Shift", "Shift")]
    [InlineData("Escape", null, "Esc")]
    [InlineData("UpArrow", null, "Up")]
    [InlineData("b", null, "B")]
    [InlineData("F5", "F5", "F5")]
    [InlineData("Space", " ", "Space")]
    public void WritesAKeyCap(string key, string? display, string expected) => Assert.Equal(expected, ControlNames.KeyCap(key, display));

    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(0.1, 0.2)]
    [InlineData(5, 3)]
    [InlineData(0, 0.5)]
    [InlineData(-1, 0.5)]
    [InlineData(double.NaN, 0.5)]
    [InlineData(double.PositiveInfinity, 0.5)]
    public void ClampsTheHoldTime(double value, double expected) => Assert.Equal(expected, ControlNames.HoldSeconds(value));

    [Fact]
    public void FiresATapOnTheReleaseOfAShortPress()
    {
        var button = new TapHold();

        Assert.Equal(PadGesture.None, button.Update(true, 10, 0.5));
        Assert.Equal(PadGesture.None, button.Update(true, 10.4, 0.5));
        Assert.Equal(PadGesture.Tap, button.Update(false, 10.45, 0.5));
        Assert.Equal(PadGesture.None, button.Update(false, 10.5, 0.5));
    }

    [Fact]
    public void FiresAHoldOnceWhenThePressReachesTheHoldTimeAndNothingOnItsRelease()
    {
        var button = new TapHold();
        button.Update(true, 10, 0.5);

        Assert.Equal(PadGesture.Hold, button.Update(true, 10.5, 0.5));
        Assert.Equal(PadGesture.None, button.Update(true, 11, 0.5));
        Assert.Equal(PadGesture.None, button.Update(false, 11.1, 0.5));
    }

    [Fact]
    public void CountsALateReleaseAfterTheHoldTimeAsAHold()
    {
        var button = new TapHold();
        button.Update(true, 10, 0.5);

        Assert.Equal(PadGesture.Hold, button.Update(false, 10.7, 0.5));
    }

    [Fact]
    public void IgnoresAButtonHeldWhenTheCardAppearsUntilItIsReleased()
    {
        var button = new TapHold();
        button.Block();

        Assert.Equal(PadGesture.None, button.Update(true, 10, 0.5));
        Assert.Equal(PadGesture.None, button.Update(true, 11, 0.5));
        Assert.Equal(PadGesture.None, button.Update(false, 11.1, 0.5));
        Assert.Equal(PadGesture.None, button.Update(true, 12, 0.5));
        Assert.Equal(PadGesture.Tap, button.Update(false, 12.1, 0.5));
    }

    [Fact]
    public void ABlockOnAReleasedButtonEndsAtOnce()
    {
        var button = new TapHold();
        button.Block();
        button.Update(false, 10, 0.5);

        button.Update(true, 10.1, 0.5);

        Assert.Equal(PadGesture.Tap, button.Update(false, 10.2, 0.5));
    }

    [Fact]
    public void SwitchesAndShowsTabs()
    {
        var state = new CardControlState();

        Assert.False(state.Apply(CardAction.ShowPerformance, Cars));
        Assert.True(state.Apply(CardAction.SwitchTab, Cars));
        Assert.Equal(CardTab.Driving, state.Tab);
        Assert.False(state.Apply(CardAction.ShowDriving, Cars));
        Assert.True(state.Apply(CardAction.ShowPerformance, Cars));
        Assert.Equal(CardTab.Performance, state.Tab);
    }

    [Fact]
    public void TurnsTheComparisonOnWithTheFirstCarByIdWhenNoneIsRemembered()
    {
        var state = new CardControlState();
        Assert.Null(state.ActiveCompareId(Cars));

        Assert.True(state.Apply(CardAction.ToggleCompare, Cars));

        Assert.Equal("brick", state.ActiveCompareId(Cars));
        Assert.True(state.Apply(CardAction.ToggleCompare, Cars));
        Assert.Null(state.ActiveCompareId(Cars));
        Assert.Equal("brick", state.CompareId);
    }

    [Fact]
    public void TurnsTheComparisonOnWithTheRememberedCarInTheCatalogsSpelling()
    {
        var state = new CardControlState();
        state.Remember(" DING ", pinned: false);

        state.Apply(CardAction.ToggleCompare, Cars);

        Assert.Equal("Ding", state.ActiveCompareId(Cars));
    }

    [Fact]
    public void FallsBackOnTheFirstCarWhenTheRememberedOneLeftTheCatalog()
    {
        var state = new CardControlState();
        state.Remember("Tinny", pinned: false);

        state.Apply(CardAction.ToggleCompare, Cars);

        Assert.Equal("brick", state.ActiveCompareId(Cars));
    }

    [Fact]
    public void CyclesForwardThroughTheCarsByIdAndOff()
    {
        var state = new CardControlState();
        var seen = new System.Collections.Generic.List<string>();
        for (int step = 0; step < 5; step++)
        {
            state.Apply(CardAction.NextCompareCar, Cars);
            seen.Add(state.ActiveCompareId(Cars) ?? "off");
        }

        Assert.Equal(["brick", "Bull", "Ding", "off", "brick"], seen);
    }

    [Fact]
    public void CyclesBackwardFromOffToTheLastCar()
    {
        var state = new CardControlState();

        state.Apply(CardAction.PreviousCompareCar, Cars);
        Assert.Equal("Ding", state.ActiveCompareId(Cars));
        state.Apply(CardAction.PreviousCompareCar, Cars);
        Assert.Equal("Bull", state.ActiveCompareId(Cars));
    }

    [Fact]
    public void AHoldTurnsTheComparisonOffAndKeepsTheCar()
    {
        var state = new CardControlState();
        state.Apply(CardAction.NextCompareCar, Cars);
        state.Apply(CardAction.NextCompareCar, Cars);

        Assert.True(state.Apply(CardAction.CompareOff, Cars));
        Assert.False(state.Apply(CardAction.CompareOff, Cars));

        Assert.Null(state.ActiveCompareId(Cars));
        Assert.Equal("Bull", state.CompareId);
    }

    [Fact]
    public void AnEmptyRememberedCarTurnsTheComparisonOffAndAnotherKeepsItOn()
    {
        var state = new CardControlState();
        state.Apply(CardAction.ToggleCompare, Cars);

        state.Remember("Ding", pinned: false);
        Assert.Equal("Ding", state.ActiveCompareId(Cars));

        state.Remember("", pinned: false);
        Assert.False(state.Comparing);
    }

    [Fact]
    public void TogglesThePinWithoutRebuildingTheCardAndTakesItBackAtAMenuOpening()
    {
        var state = new CardControlState();

        Assert.False(state.Apply(CardAction.TogglePin, []));
        Assert.True(state.Pinned);
        Assert.False(state.Apply(CardAction.TogglePin, []));
        Assert.False(state.Pinned);

        state.Remember("", pinned: true);
        Assert.True(state.Pinned);
    }

    [Fact]
    public void AnEmptyCatalogLeavesTheComparisonOff()
    {
        var state = new CardControlState();

        Assert.False(state.Apply(CardAction.ToggleCompare, []));
        Assert.False(state.Apply(CardAction.NextCompareCar, []));
        Assert.Null(state.ActiveCompareId([]));
    }
}
