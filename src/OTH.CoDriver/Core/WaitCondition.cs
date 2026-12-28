using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.CoDriver.Core;

/// <summary>
/// The words of <c>wait until [timeout] &lt;path&gt; &lt;value&gt;</c>. The path runs through the <c>state</c>
/// reply (<c>merchant.open</c>) or, after <c>graphics.</c>, the <c>graphics</c> reply, or names a UI object and one of its fields: <c>ui.&lt;object
/// name&gt;.&lt;field&gt;</c>, split at the last dot, so an object name may hold dots
/// (<c>ui.OTH.GarageStatistics.Card.active</c>).
/// </summary>
internal sealed record WaitCondition(double TimeoutSeconds, string Path, string Expected, string? UiObject, string? UiField)
{
    private const string UiPrefix = "ui.";

    /// <summary>Parses the words after <c>wait</c>, <c>until</c> first. Throws <see cref="ArgumentException"/> on a wrong use.</summary>
    public static WaitCondition Parse(IReadOnlyList<string> words)
    {
        // A first word that is a number is the timeout when a path and a value follow it: a path is never a number.
        int first = 1;
        double timeout = Runner.DefaultWaitTimeoutSeconds;
        if (words.Count >= 4 && StatePath.TryParseNumber(words[1], out double given))
        {
            if (given <= 0)
            {
                throw new ArgumentException($"a wait's timeout is a number of seconds above 0: {words[1]}");
            }
            timeout = given;
            first = 2;
        }
        if (words.Count < first + 2)
        {
            throw new ArgumentException("wait until takes [timeout] <path> <value>");
        }
        string path = words[first];
        string expected = string.Join(' ', words.Skip(first + 1));
        if (!path.StartsWith(UiPrefix, StringComparison.Ordinal))
        {
            return new WaitCondition(timeout, path, expected, null, null);
        }
        int lastDot = path.LastIndexOf('.');
        if (lastDot <= UiPrefix.Length)
        {
            throw new ArgumentException($"a UI path is ui.<object name>.<field>: {path}");
        }
        return new WaitCondition(timeout, path, expected, path[UiPrefix.Length..lastDot], path[(lastDot + 1)..]);
    }
}
