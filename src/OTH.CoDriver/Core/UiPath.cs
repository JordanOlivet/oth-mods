using System;
using System.Collections.Generic;
using System.Globalization;

namespace OTH.CoDriver.Core;

/// <summary>One step down from an object: a child of that name, or the child at that place (from 0) when Name is null.</summary>
internal readonly record struct UiPathStep(string? Name, int Index);

/// <summary>
/// What <c>ui</c> and <c>click</c> name: an object found by name among the loaded scenes, then steps down its
/// children, split by '/': a child's name, or <c>#n</c> for its n-th child from 0, which tells apart siblings
/// of one name (<c>RegionSelectionMenu(Clone)/Viewport/#1</c>).
/// </summary>
internal sealed record UiPath(string Text, string Root, IReadOnlyList<UiPathStep> Steps)
{
    /// <summary>Parses a path. Throws <see cref="ArgumentException"/> on an empty step or a wrong child number.</summary>
    public static UiPath Parse(string text)
    {
        string[] parts = text.Split('/');
        if (parts[0].Length == 0)
        {
            throw new ArgumentException($"a UI path starts with an object's name: {text}");
        }
        var steps = new List<UiPathStep>();
        foreach (string part in parts[1..])
        {
            steps.Add(Step(part, text));
        }
        return new UiPath(text, parts[0], steps);
    }

    private static UiPathStep Step(string part, string text)
    {
        if (part.Length == 0)
        {
            throw new ArgumentException($"a UI path has no empty step: {text}");
        }
        if (!part.StartsWith('#'))
        {
            return new UiPathStep(part, 0);
        }
        if (!int.TryParse(part[1..], NumberStyles.None, CultureInfo.InvariantCulture, out int index))
        {
            throw new ArgumentException($"#n in a UI path is a child's place from 0: {part} in {text}");
        }
        return new UiPathStep(null, index);
    }
}
