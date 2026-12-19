using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace OTH.CoDriver.Core;

/// <summary>
/// A dotted path through a reply's fields, and the comparison rules of <c>wait until</c>, the same as
/// Rehearsal's: two numbers by value (a text that reads as a number counts as one), null and NaN as <c>null</c>, a path that leads nowhere as <c>absent</c>,
/// anything else by its text with its words joined by one space. A map or a list is refused.
/// </summary>
internal static class StatePath
{
    public const string Absent = "absent";
    public const string Null = "null";

    /// <summary>
    /// The value at <paramref name="path"/>. A key may hold dots itself: at each level the longest key that
    /// exists wins, with no going back to a shorter one.
    /// </summary>
    public static bool TryFind(IReadOnlyDictionary<string, object?> root, string path, out object? value)
    {
        string[] segments = path.Split('.');
        IReadOnlyDictionary<string, object?> map = root;
        int start = 0;
        while (true)
        {
            int end = segments.Length;
            for (; end > start; end--)
            {
                if (map.ContainsKey(string.Join('.', segments[start..end])))
                {
                    break;
                }
            }
            if (end == start)
            {
                value = null;
                return false;
            }
            object? found = map[string.Join('.', segments[start..end])];
            if (end == segments.Length)
            {
                value = found;
                return true;
            }
            if (found is not IReadOnlyDictionary<string, object?> next)
            {
                value = null;
                return false;
            }
            map = next;
            start = end;
        }
    }

    /// <summary>
    /// Whether the value at <paramref name="path"/> is <paramref name="expected"/>. <paramref name="actual"/>
    /// is the value's text, for the reply. Throws <see cref="ArgumentException"/> when the path leads to a map
    /// or a list, which a wait can never match.
    /// </summary>
    public static bool Matches(IReadOnlyDictionary<string, object?> root, string path, string expected, out string actual)
    {
        if (!TryFind(root, path, out object? value))
        {
            actual = Absent;
            return Normalize(expected) == Absent;
        }
        if (value is IReadOnlyDictionary<string, object?> || (value is IEnumerable && value is not string))
        {
            throw new ArgumentException($"{path} is a map or a list: wait for one of its keys");
        }
        actual = Text(value);
        if (TryParseNumber(actual, out double number) && TryParseNumber(expected, out double wanted))
        {
            return number == wanted;
        }
        return actual == Normalize(expected);
    }

    private static string Text(object? value) => value switch
    {
        null => Null,
        bool flag => flag ? "true" : "false",
        double number when double.IsNaN(number) => Null,
        float number when float.IsNaN(number) => Null,
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        _ => Normalize(value.ToString() ?? Null),
    };

    private static string Normalize(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>A number written in a command: invariant culture, an exponent allowed.</summary>
    public static bool TryParseNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && double.IsFinite(number);
}
