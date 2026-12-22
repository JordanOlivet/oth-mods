using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OTH.CoDriver.Core;
using Xunit;

namespace OTH.CoDriver.Tests;

public class RunnerTests
{
    private readonly FakeProbe probe = new();
    private readonly Runner runner;

    public RunnerTests()
    {
        runner = new Runner(probe, "shots");
    }

    private void Enqueue(params string[] lines) => runner.Enqueue("a.cmd", lines);

    private List<string> Lines(double now) => runner.Tick(now).Select(answer => answer.Reply.ToJsonLine(answer.Command)).ToList();

    [Fact]
    public void AnswersEachCommandInOrderAndSkipsComments()
    {
        Enqueue("# look", "state", "", "ui Card");

        List<string> lines = Lines(0);

        Assert.Equal(2, lines.Count);
        Assert.StartsWith("{\"file\":\"a.cmd\",\"line\":2,\"cmd\":\"state\",\"ok\":true,\"scene\":\"Garage\"", lines[0]);
        Assert.StartsWith("{\"file\":\"a.cmd\",\"line\":4,\"cmd\":\"ui Card\",\"ok\":true,\"exists\":true", lines[1]);
        Assert.Equal(0, runner.Pending);
    }

    [Fact]
    public void FailsAnUnknownCommand()
    {
        Enqueue("jump");

        Reply reply = runner.Tick(0).Single().Reply;

        Assert.False(reply.Ok);
        Assert.Equal("unknown command or wrong use: jump", reply.Error);
    }

    [Fact]
    public void AnswersTheRestOfAFileAsNotRunOnceACommandFailed()
    {
        Enqueue("state", "jump", "# then", "state", "quit");

        var answers = runner.Tick(0);

        Assert.Equal(4, answers.Count);
        Assert.True(answers[0].Reply.Ok);
        Assert.False(answers[1].Reply.Ok);
        Assert.Equal(
            "{\"file\":\"a.cmd\",\"line\":4,\"cmd\":\"state\",\"ok\":false,\"skipped\":true,\"error\":\"not run: line 2 failed\"}",
            answers[2].Reply.ToJsonLine(answers[2].Command));
        Assert.Equal("not run: line 2 failed", answers[3].Reply.Error);
        Assert.False(probe.QuitAsked);
        Assert.Equal(0, runner.Pending);
    }

    [Fact]
    public void AFailedGuardKeepsTheKeyAfterItFromBeingPressed()
    {
        Enqueue("wait until 3 merchant.open true", "key Enter", "state");
        runner.Tick(0);

        var answers = runner.Tick(3);

        Assert.Equal(3, answers.Count);
        Assert.Equal("merchant.open is false, not true, after 3 s", answers[0].Reply.Error);
        Assert.Equal(true, answers[1].Reply.Fields["skipped"]);
        Assert.Null(probe.PressedKey);
        Assert.Equal(0, runner.Pending);
    }

    [Fact]
    public void RunsTheNextFilesAfterAFailedOneTheSameNameIncluded()
    {
        runner.Enqueue("a.cmd", ["jump", "state"]);
        runner.Enqueue("b.cmd", ["state"]);
        runner.Enqueue("a.cmd", ["state"]);

        var answers = runner.Tick(0);

        Assert.Equal("a.cmd:1:False|a.cmd:2:False|b.cmd:1:True|a.cmd:1:True",
            string.Join('|', answers.Select(answer => $"{answer.Command.File}:{answer.Command.Line}:{answer.Reply.Ok}")));
    }

    [Fact]
    public void AnswersACommandTheGameFailsUnexpectedly()
    {
        probe.StateFailure = new NotSupportedException("Stack empty.");
        Enqueue("state", "ui Card");

        var answers = runner.Tick(0);

        Assert.Equal(2, answers.Count);
        Assert.Equal("NotSupportedException: Stack empty.", answers[0].Reply.Error);
        Assert.Equal("not run: line 1 failed", answers[1].Reply.Error);
        Assert.Equal(0, runner.Pending);
    }

    [Fact]
    public void HoldsTheNextCommandsWhileItWaits()
    {
        Enqueue("wait seconds 2", "state");

        Assert.Empty(runner.Tick(10));
        Assert.Equal(2, runner.Pending);
        Assert.Empty(runner.Tick(11.9));

        var answers = runner.Tick(12);

        Assert.Equal("wait seconds 2|state", string.Join('|', answers.Select(answer => answer.Command.Text)));
    }

    [Fact]
    public void AnswersAWaitUntilWhenTheValueComes()
    {
        Enqueue("wait until merchant.open true");
        Assert.Empty(runner.Tick(0));

        probe.MerchantOpen = true;
        Assert.Empty(runner.Tick(0.05));
        var answers = runner.Tick(0.1);

        Assert.True(answers.Single().Reply.Ok);
        Assert.Equal("Garage", answers.Single().Reply.Fields["scene"]);
    }

    [Fact]
    public void FailsAWaitUntilAtItsDeadlineWithTheValueItHad()
    {
        Enqueue("wait until 3 merchant.open true");
        runner.Tick(0);
        Assert.Empty(runner.Tick(2.9));

        Reply reply = runner.Tick(3).Single().Reply;

        Assert.False(reply.Ok);
        Assert.Equal("merchant.open is false, not true, after 3 s", reply.Error);
    }

    [Fact]
    public void WaitsOnAUiObjectsField()
    {
        Enqueue("wait until ui.OTH.Card.text 512");

        Reply reply = runner.Tick(0).Single().Reply;

        Assert.True(reply.Ok);
        Assert.Equal("OTH.Card", probe.LastUiName);
    }

    [Fact]
    public void FailsAWaitOnAMapAtOnce()
    {
        Enqueue("wait until merchant x", "state");

        var answers = runner.Tick(0);

        Assert.Equal("merchant is a map or a list: wait for one of its keys", answers[0].Reply.Error);
        Assert.Equal(2, answers.Count);
    }

    [Fact]
    public void AnswersACaptureOnceItIsWritten()
    {
        Enqueue("screenshot card-1");
        string path = Path.Combine("shots", "card-1.png");

        Assert.Empty(runner.Tick(0));
        Assert.Equal(path, probe.ShotAsked);

        probe.ShotWritten = true;
        Reply reply = runner.Tick(0.2).Single().Reply;

        Assert.True(reply.Ok);
        Assert.Equal(path, reply.Fields["path"]);
    }

    [Fact]
    public void FailsACaptureNotWrittenInTime()
    {
        Enqueue("screenshot card");
        runner.Tick(0);

        Reply reply = runner.Tick(Runner.ScreenshotTimeoutSeconds).Single().Reply;

        Assert.False(reply.Ok);
    }

    [Fact]
    public void ClicksTheObjectOfTheWholeName()
    {
        Enqueue("click Play Button");

        Reply reply = runner.Tick(0).Single().Reply;

        Assert.True(reply.Ok);
        Assert.Equal("Play Button", probe.LastClicked);
        Assert.Equal("pointerClick", reply.Fields["handler"]);
    }

    [Fact]
    public void FailsAClickTheGameRefusesWithItsReason()
    {
        probe.ClickRefusal = "Play is not interactable";
        Enqueue("click Play", "state");

        var answers = runner.Tick(0);

        Assert.Equal("Play is not interactable", answers[0].Reply.Error);
        Assert.Equal(2, answers.Count);
    }

    [Fact]
    public void AnswersQuitAfterAskingTheGameToQuit()
    {
        Enqueue("quit");

        Reply reply = runner.Tick(0).Single().Reply;

        Assert.True(reply.Ok);
        Assert.True(probe.QuitAsked);
    }

    [Fact]
    public void PressesAKeyAndAnswersOnceItIsReleasedAfterTheHold()
    {
        Enqueue("key F", "state");

        Assert.Empty(runner.Tick(10));
        Assert.Equal("F", probe.PressedKey);
        Assert.Null(probe.ReleasedKey);
        Assert.Empty(runner.Tick(10 + (Runner.KeyHoldSeconds / 2)));

        Assert.Empty(runner.Tick(10 + Runner.KeyHoldSeconds));
        Assert.Equal("F", probe.ReleasedKey);
        var answers = runner.Tick(10 + Runner.KeyHoldSeconds + 0.016);

        Assert.Equal("key F|state", string.Join('|', answers.Select(answer => answer.Command.Text)));
        Assert.Equal("<Keyboard>/f", answers[0].Reply.Fields["control"]);
    }

    // The game applies a queued release at its next input update: a key pressed on the release's frame would copy the
    // keyboard's state with the first key still down, and press it again.
    [Fact]
    public void AnswersAKeyOnTheTickAfterItsReleaseSoTheNextKeyWaitsAFrame()
    {
        Enqueue("key C", "key D");

        runner.Tick(10);
        Assert.Empty(runner.Tick(10 + Runner.KeyHoldSeconds));
        Assert.Equal("C", probe.ReleasedKey);
        Assert.Equal("C", probe.PressedKey);

        var answers = runner.Tick(10 + Runner.KeyHoldSeconds + 0.016);

        Assert.Equal("key C", answers.Single().Command.Text);
        Assert.Equal("D", probe.PressedKey);
    }

    [Fact]
    public void TypesTheWholeTextAfterTheVerb()
    {
        Enqueue("type Hello 0.5");

        Reply reply = runner.Tick(0).Single().Reply;

        Assert.True(reply.Ok);
        Assert.Equal("Hello 0.5", probe.Typed);
    }

    [Fact]
    public void HoldsTheMouseButtonAtThePlaceAcrossTheObject()
    {
        Enqueue("mouse 0.25 Main Panel/Row0");

        Assert.Empty(runner.Tick(0));
        Assert.Equal("0.25 at Main Panel/Row0", probe.MousePressed);
        Assert.False(probe.MouseReleased);

        Assert.Empty(runner.Tick(Runner.KeyHoldSeconds));
        Assert.True(probe.MouseReleased);
        Assert.True(runner.Tick(Runner.KeyHoldSeconds + 0.02).Single().Reply.Ok);
    }

    [Fact]
    public void MovesTheMouseOverAnObjectWithoutAPress()
    {
        Enqueue("mouse over Main Panel/Row0");

        Assert.True(runner.Tick(0).Single().Reply.Ok);
        Assert.Equal("over Main Panel/Row0", probe.MousePressed);
    }

    [Theory]
    [InlineData("mouse Row0 Row1")]
    [InlineData("mouse 1.5 Row0")]
    public void FailsAMouseWithoutAPlaceAcross(string line)
    {
        Enqueue(line);

        Assert.StartsWith("mouse takes a place", runner.Tick(0).Single().Reply.Error);
        Assert.Null(probe.MousePressed);
    }

    [Fact]
    public void FailsATypeWithoutText()
    {
        Enqueue("type");

        Assert.Equal("unknown command or wrong use: type", runner.Tick(0).Single().Reply.Error);
        Assert.Null(probe.Typed);
    }

    [Fact]
    public void FailsAKeyTheGameRefusesWithItsReasonAndReleasesNothing()
    {
        probe.KeyRefusal = "no key named Foo";
        Enqueue("key Foo", "state");

        var answers = runner.Tick(0);

        Assert.Equal("no key named Foo", answers[0].Reply.Error);
        Assert.Equal(2, answers.Count);
        Assert.Null(probe.ReleasedKey);
    }

    [Fact]
    public void PressesAPadButtonOnAnXboxPadAddedAtTheFirstPressAndAnswersAfterItsRelease()
    {
        Enqueue("pad rightStickButton", "state");

        Assert.Empty(runner.Tick(10));
        Assert.Equal(["XInputControllerWindows"], probe.AddedPads);
        Assert.Equal("rightStickButton", probe.PressedButton);
        Assert.Null(probe.ReleasedButton);
        Assert.Empty(runner.Tick(10 + (Runner.KeyHoldSeconds / 2)));

        Assert.Empty(runner.Tick(10 + Runner.KeyHoldSeconds));
        Assert.Equal("rightStickButton", probe.ReleasedButton);
        var answers = runner.Tick(10 + Runner.KeyHoldSeconds + 0.016);

        Assert.Equal("pad rightStickButton|state", string.Join('|', answers.Select(answer => answer.Command.Text)));
        Assert.Equal("/CoDriverPad/rightStickButton", answers[0].Reply.Fields["control"]);
    }

    [Fact]
    public void HoldsAPadButtonForTheSecondsGiven()
    {
        Enqueue("pad selectButton 1.5");

        runner.Tick(10);
        Assert.Empty(runner.Tick(11.4));
        Assert.Null(probe.ReleasedButton);
        Assert.Empty(runner.Tick(11.5));
        Assert.Equal("selectButton", probe.ReleasedButton);

        Assert.True(runner.Tick(11.516).Single().Reply.Ok);
    }

    [Fact]
    public void AddsThePadOnceForAllItsPresses()
    {
        Enqueue("pad buttonNorth", "pad buttonNorth");

        for (double now = 0; now < 1; now += 0.016)
        {
            runner.Tick(now);
        }

        Assert.Equal(0, runner.Pending);
        Assert.Single(probe.AddedPads);
    }

    [Fact]
    public void PlaysAPlayStationPadAfterPadDeviceThenAnXboxPadAgain()
    {
        Enqueue("pad device PlayStation", "pad rightStickButton", "pad device xbox");

        var answers = runner.Tick(10);
        runner.Tick(10 + Runner.KeyHoldSeconds);
        answers = answers.Concat(runner.Tick(10 + Runner.KeyHoldSeconds + 0.016)).ToList();

        Assert.All(answers, answer => Assert.True(answer.Reply.Ok));
        Assert.Equal("DualShock4GamepadHID", answers[0].Reply.Fields["layout"]);
        Assert.Equal(["DualShock4GamepadHID", "XInputControllerWindows"], probe.AddedPads);
    }

    [Fact]
    public void FailsAPadButtonTheGameRefusesWithItsReasonAndReleasesNothing()
    {
        probe.ButtonRefusal = "no pad button named jump";
        Enqueue("pad jump", "state");

        var answers = runner.Tick(0);

        Assert.Equal("no pad button named jump", answers[0].Reply.Error);
        Assert.Equal(2, answers.Count);
        Assert.Null(probe.ReleasedButton);
    }

    [Theory]
    [InlineData("click")]
    [InlineData("click Menu//Play")]
    [InlineData("ui /Menu")]
    [InlineData("quit now")]
    [InlineData("key")]
    [InlineData("key F G")]
    [InlineData("key 2")]
    [InlineData("key Space,Enter")]
    [InlineData("pad 1")]
    [InlineData("screenshot ../escape")]
    [InlineData("screenshot .hidden")]
    [InlineData("wait seconds -1")]
    [InlineData("wait seconds soon")]
    [InlineData("pad")]
    [InlineData("pad selectButton 0")]
    [InlineData("pad selectButton -1")]
    [InlineData("pad selectButton soon")]
    [InlineData("pad selectButton 1 2")]
    [InlineData("pad device")]
    [InlineData("pad device gamecube")]
    [InlineData("pad device xbox one")]
    public void RefusesAWrongArgument(string line)
    {
        Enqueue(line);

        Reply reply = runner.Tick(0).Single().Reply;

        Assert.False(reply.Ok);
        Assert.Null(probe.ShotAsked);
        Assert.Null(probe.LastClicked);
        Assert.Null(probe.LastUiName);
        Assert.False(probe.QuitAsked);
        Assert.Null(probe.PressedKey);
        Assert.Empty(probe.AddedPads);
        Assert.Null(probe.PressedButton);
    }

    private sealed class FakeProbe : IGameProbe
    {
        public bool MerchantOpen { get; set; }

        public bool ShotWritten { get; set; }

        public string? ShotAsked { get; private set; }

        public string? LastUiName { get; private set; }

        public string? LastClicked { get; private set; }

        public string? ClickRefusal { get; set; }

        public Exception? StateFailure { get; set; }

        public bool QuitAsked { get; private set; }

        public string? PressedKey { get; private set; }

        public string? ReleasedKey { get; private set; }

        public string? KeyRefusal { get; set; }

        public IReadOnlyDictionary<string, object?> State()
        {
            if (StateFailure != null)
            {
                throw StateFailure;
            }
            return new Dictionary<string, object?>
            {
                ["scene"] = "Garage",
                ["merchant"] = new Dictionary<string, object?> { ["open"] = MerchantOpen },
            };
        }

        public IReadOnlyDictionary<string, object?> Ui(UiPath path)
        {
            LastUiName = path.Text;
            return new Dictionary<string, object?> { ["exists"] = true, ["active"] = true, ["text"] = "512" };
        }

        public void StartScreenshot(string path) => ShotAsked = path;

        public bool ScreenshotWritten(string path) => ShotWritten && path == ShotAsked;

        public IReadOnlyDictionary<string, object?> Click(UiPath path)
        {
            string objectName = path.Text;
            if (ClickRefusal != null)
            {
                throw new InvalidOperationException(ClickRefusal);
            }
            LastClicked = objectName;
            return new Dictionary<string, object?> { ["path"] = "Canvas/" + objectName, ["handler"] = "pointerClick" };
        }

        public void Quit() => QuitAsked = true;

        public IReadOnlyDictionary<string, object?> PressKey(string keyName)
        {
            if (KeyRefusal != null)
            {
                throw new InvalidOperationException(KeyRefusal);
            }
            PressedKey = keyName;
            return new Dictionary<string, object?> { ["control"] = "<Keyboard>/" + keyName.ToLowerInvariant() };
        }

        public void ReleaseKey(string keyName) => ReleasedKey = keyName;

        public string? Typed { get; private set; }

        public IReadOnlyDictionary<string, object?> TypeText(string text)
        {
            Typed = text;
            return new Dictionary<string, object?> { ["characters"] = text.Length };
        }

        public string? MousePressed { get; private set; }

        public bool MouseReleased { get; private set; }

        public IReadOnlyDictionary<string, object?> PressMouse(UiPath path, double across)
        {
            MousePressed = $"{across.ToString(System.Globalization.CultureInfo.InvariantCulture)} at {path.Text}";
            return new Dictionary<string, object?> { ["path"] = path.Text };
        }

        public IReadOnlyDictionary<string, object?> MoveMouse(UiPath path)
        {
            MousePressed = "over " + path.Text;
            return new Dictionary<string, object?> { ["path"] = path.Text };
        }

        public void ReleaseMouse() => MouseReleased = true;

        public List<string> AddedPads { get; } = [];

        public string? PressedButton { get; private set; }

        public string? ReleasedButton { get; private set; }

        public string? ButtonRefusal { get; set; }

        public IReadOnlyDictionary<string, object?> AddPad(string layout)
        {
            AddedPads.Add(layout);
            return new Dictionary<string, object?> { ["layout"] = layout };
        }

        public IReadOnlyDictionary<string, object?> PressPadButton(string button)
        {
            if (ButtonRefusal != null)
            {
                throw new InvalidOperationException(ButtonRefusal);
            }
            PressedButton = button;
            return new Dictionary<string, object?> { ["control"] = "/CoDriverPad/" + button };
        }

        public void ReleasePadButton(string button) => ReleasedButton = button;
    }
}
