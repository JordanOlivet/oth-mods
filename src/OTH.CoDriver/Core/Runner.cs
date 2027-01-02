using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace OTH.CoDriver.Core;

/// <summary>
/// Runs the commands of the inbox in order, one reply each. A command that waits (a wait, a capture being
/// written) holds the ones after it until it answers. A failed command ends its file: the commands after it
/// answer as not run, so a guard can stand before a key that writes to the save (ADR-016).
/// </summary>
internal sealed class Runner
{
    public const double DefaultWaitTimeoutSeconds = 10;
    public const double ScreenshotTimeoutSeconds = 10;
    // A wait reads the game at most this often: a UI lookup walks every object of the scene.
    public const double WaitPollSeconds = 0.1;
    // A key or a pad button stays down this long, and at least one frame: the game reads it in its next input update.
    public const double KeyHoldSeconds = 0.1;

    private static readonly Regex ShotName = new("^[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.CultureInvariant);

    // Enum.TryParse takes "2" as the key of value 2 (Enter) and "Space,Enter" as a flag sum: a key or button is
    // named by a word, so a number never presses a control that writes to the save.
    private static readonly Regex ControlName = new("^[A-Za-z][A-Za-z0-9]*$", RegexOptions.CultureInvariant);

    private readonly IGameProbe probe;
    private readonly string shotsFolder;
    private readonly bool windows;
    // One queue per file read, in reading order: a failure drops the rest of its own file only.
    private readonly Queue<Queue<Command>> files = new();
    private Command? waiting;
    private Func<double, Reply?>? poll;
    private bool padAdded;

    /// <param name="windows">Whether the game is its Windows version, which has pad layouts of its own.</param>
    public Runner(IGameProbe probe, string shotsFolder, bool windows)
    {
        this.probe = probe;
        this.shotsFolder = shotsFolder;
        this.windows = windows;
    }

    /// <summary>Commands not answered yet, the waiting one included.</summary>
    public int Pending => files.Sum(file => file.Count) + (waiting == null ? 0 : 1);

    /// <summary>Queues the commands of one file's lines, numbered from 1; blank lines and comments are skipped.</summary>
    public void Enqueue(string file, IReadOnlyList<string> lines)
    {
        var commands = new Queue<Command>();
        for (int index = 0; index < lines.Count; index++)
        {
            Command? command = Command.Parse(file, index + 1, lines[index]);
            if (command != null)
            {
                commands.Enqueue(command);
            }
        }
        if (commands.Count > 0)
        {
            files.Enqueue(commands);
        }
    }

    /// <summary>Runs what can run at <paramref name="nowSeconds"/>, and gives the outbox lines of the answered commands.</summary>
    public IReadOnlyList<(Command Command, Reply Reply)> Tick(double nowSeconds)
    {
        var answered = new List<(Command, Reply)>();
        while (true)
        {
            if (waiting != null)
            {
                Reply? reply = Guard(() => poll!(nowSeconds));
                if (reply == null)
                {
                    return answered;
                }
                Answer(answered, waiting, reply);
                waiting = null;
                poll = null;
            }
            if (files.Count == 0)
            {
                return answered;
            }
            Command next = files.Peek().Dequeue();
            Reply? immediate = Guard(() => Start(next, nowSeconds));
            if (immediate != null)
            {
                Answer(answered, next, immediate);
            }
            else
            {
                waiting = next;
            }
        }
    }

    // Adds the reply, ends the file on a failure, and drops the file once its last command answered.
    private void Answer(List<(Command, Reply)> answered, Command command, Reply reply)
    {
        answered.Add((command, reply));
        Queue<Command> file = files.Peek();
        if (!reply.Ok)
        {
            string error = $"not run: line {command.Line} failed";
            while (file.Count > 0)
            {
                answered.Add((file.Dequeue(), Reply.Skipped(error)));
            }
        }
        if (file.Count == 0)
        {
            files.Dequeue();
        }
    }

    // A command that throws answers with the exception's message, so a script sees why it failed. Any other
    // exception (the game's own, through the interop) answers too, with its type: unanswered, the command
    // would be lost and its script would wait to its deadline. The driver logs every failed reply.
    private static Reply? Guard(Func<Reply?> step)
    {
        try
        {
            return step();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or FormatException)
        {
            return Reply.Failure(exception.Message);
        }
        catch (Exception exception)
        {
            return Reply.Failure($"{exception.GetType().Name}: {exception.Message}");
        }
    }

    // The reply of a command that answers at once, or null after setting the poll of one that waits.
    private Reply? Start(Command command, double nowSeconds)
    {
        IReadOnlyList<string> words = command.Words;
        switch (command.Verb)
        {
            case "state" when words.Count == 0:
                return Reply.Success(probe.State());
            case "ui" when words.Count > 0:
                return Reply.Success(probe.Ui(UiPath.Parse(string.Join(' ', words))));
            case "click" when words.Count > 0:
                return Reply.Success(probe.Click(UiPath.Parse(string.Join(' ', words))));
            case "key" when words.Count == 1 && !ControlName.IsMatch(words[0]):
                return Reply.Failure($"a key is named by a word of letters and digits, starting with a letter: {words[0]}");
            case "key" when words.Count == 1:
                return StartPress(probe.PressKey(words[0]), () => probe.ReleaseKey(words[0]), nowSeconds + KeyHoldSeconds);
            case "type" when words.Count > 0:
                return Reply.Success(probe.TypeText(string.Join(' ', words)));
            case "mouse" when words.Count >= 2 && words[0] == "over":
                return Reply.Success(probe.MoveMouse(UiPath.Parse(string.Join(' ', words.Skip(1)))));
            case "mouse" when words.Count >= 2:
                return StartMouse(words, nowSeconds);
            case "pad" when words.Count == 2 && words[0] == "device":
                return AddPad(PadFamily.LayoutOf(words[1], windows));
            case "pad" when words.Count is 1 or 2 && words[0] != "device":
                return StartPad(words, nowSeconds);
            case "weather" when words.Count > 0:
                return Reply.Success(probe.SetWeather(string.Join(' ', words)));
            case "time" when words.Count == 1:
                return int.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hours) && hours < 24
                    ? Reply.Success(probe.SetTime(hours))
                    : Reply.Failure($"time takes an hour of the day, from 0 to 23: {words[0]}");
            case "quit" when words.Count == 0:
                probe.Quit();
                return Reply.Success();
            case "screenshot" when words.Count == 1:
                return StartScreenshot(words[0], nowSeconds);
            case "graphics" when words.Count == 0:
                return Reply.Success(probe.Graphics());
            case "graphics" when words.Count == 2:
                return ControlName.IsMatch(words[0]) && int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out int level)
                    ? Reply.Success(probe.ApplyGraphics(words[0], level))
                    : Reply.Failure($"graphics takes an option's name and its level, 0 or more: {words[0]} {words[1]}");
            case "frames" when words.Count == 2:
                return StartFrames(words[0], words[1], nowSeconds);
            case "wait" when words.Count == 2 && words[0] == "seconds":
                return StartWaitSeconds(words[1], nowSeconds);
            case "wait" when words.Count >= 3 && words[0] == "until":
                return StartWaitUntil(words, nowSeconds);
            default:
                return Reply.Failure($"unknown command or wrong use: {command.Text}");
        }
    }

    private Reply? StartScreenshot(string name, double nowSeconds)
    {
        if (!ShotName.IsMatch(name))
        {
            return Reply.Failure($"a capture name holds letters, digits, '.', '-' and '_' only: {name}");
        }
        string path = Path.Combine(shotsFolder, name + ".png");
        probe.StartScreenshot(path);
        double deadline = nowSeconds + ScreenshotTimeoutSeconds;
        var fields = new Dictionary<string, object?> { ["path"] = path };
        poll = now =>
        {
            if (probe.ScreenshotWritten(path))
            {
                return Reply.Success(fields);
            }
            return now >= deadline
                ? Reply.Failure($"the capture was not written after {ScreenshotTimeoutSeconds} s", fields)
                : null;
        };
        return null;
    }

    // The times go to a file: a minute holds thousands of them, too many for a reply line.
    private Reply? StartFrames(string name, string seconds, double nowSeconds)
    {
        if (!ShotName.IsMatch(name))
        {
            return Reply.Failure($"a recording name holds letters, digits, '.', '-' and '_' only: {name}");
        }
        if (!StatePath.TryParseNumber(seconds, out double duration) || duration <= 0)
        {
            return Reply.Failure($"frames are recorded for a number of seconds above 0: {seconds}");
        }
        string path = Path.Combine(shotsFolder, name + ".frames.txt");
        probe.StartFrames();
        double end = nowSeconds + duration;
        poll = now => now >= end ? Reply.Success(probe.StopFrames(path)) : null;
        return null;
    }

    private Reply? StartMouse(IReadOnlyList<string> words, double nowSeconds)
    {
        if (!StatePath.TryParseNumber(words[0], out double across) || across is < 0 or > 1)
        {
            return Reply.Failure($"mouse takes a place across the object, from 0 (left) to 1 (right), then the object: {words[0]}");
        }
        UiPath path = UiPath.Parse(string.Join(' ', words.Skip(1)));
        return StartPress(probe.PressMouse(path, across), probe.ReleaseMouse, nowSeconds + KeyHoldSeconds);
    }

    private Reply AddPad(string layout)
    {
        IReadOnlyDictionary<string, object?> fields = probe.AddPad(layout);
        padAdded = true;
        return Reply.Success(fields);
    }

    private Reply? StartPad(IReadOnlyList<string> words, double nowSeconds)
    {
        if (!ControlName.IsMatch(words[0]))
        {
            return Reply.Failure($"a pad button is named by a word of letters and digits, starting with a letter: {words[0]}");
        }
        double hold = KeyHoldSeconds;
        if (words.Count == 2 && (!StatePath.TryParseNumber(words[1], out hold) || hold <= 0))
        {
            return Reply.Failure($"a pad button is held a number of seconds above 0: {words[1]}");
        }
        if (!padAdded)
        {
            AddPad(PadFamily.XboxLayout(windows));
        }
        string button = words[0];
        return StartPress(probe.PressPadButton(button), () => probe.ReleasePadButton(button), nowSeconds + hold);
    }

    // The release comes on a later frame than the press, so the game's input update reads the key or button down.
    // It answers one tick after its release: the game applies the queued release at its next input update, and a
    // press before that would copy the device's state with this control still down, and press it again.
    private Reply? StartPress(IReadOnlyDictionary<string, object?> fields, Action release, double releaseAt)
    {
        bool released = false;
        poll = now =>
        {
            if (released)
            {
                return Reply.Success(fields);
            }
            if (now < releaseAt)
            {
                return null;
            }
            release();
            released = true;
            return null;
        };
        return null;
    }

    private Reply? StartWaitSeconds(string seconds, double nowSeconds)
    {
        if (!StatePath.TryParseNumber(seconds, out double duration) || duration < 0)
        {
            return Reply.Failure($"wait seconds takes a number of seconds, 0 or more: {seconds}");
        }
        double end = nowSeconds + duration;
        poll = now => now >= end ? Reply.Success() : null;
        return null;
    }

    private const string GraphicsPrefix = "graphics.";

    private Reply? StartWaitUntil(IReadOnlyList<string> words, double nowSeconds)
    {
        WaitCondition condition = WaitCondition.Parse(words);
        double deadline = nowSeconds + condition.TimeoutSeconds;
        double nextRead = nowSeconds;
        poll = now =>
        {
            if (now < nextRead && now < deadline)
            {
                return null;
            }
            nextRead = now + WaitPollSeconds;
            IReadOnlyDictionary<string, object?> fields = Read(condition, out string fieldPath);
            if (StatePath.Matches(fields, fieldPath, condition.Expected, out string actual))
            {
                return Reply.Success(fields);
            }
            if (now >= deadline)
            {
                string waited = condition.TimeoutSeconds.ToString(CultureInfo.InvariantCulture);
                return Reply.Failure($"{condition.Path} is {actual}, not {condition.Expected}, after {waited} s", fields);
            }
            return null;
        };
        return null;
    }

    // The reply a condition reads, and the path to its value within it.
    private IReadOnlyDictionary<string, object?> Read(WaitCondition condition, out string fieldPath)
    {
        if (condition.UiObject != null)
        {
            fieldPath = condition.UiField!;
            return probe.Ui(UiPath.Parse(condition.UiObject));
        }
        if (condition.Path.StartsWith(GraphicsPrefix, StringComparison.Ordinal))
        {
            fieldPath = condition.Path[GraphicsPrefix.Length..];
            return probe.Graphics();
        }
        fieldPath = condition.Path;
        return probe.State();
    }
}
