using System;
using System.Collections.Generic;

namespace OTH.CoDriver.Core;

/// <summary>One line of a command file: its place in the file, its text, its verb and the words after it.</summary>
internal sealed record Command(string File, int Line, string Text, string Verb, IReadOnlyList<string> Words)
{
    /// <summary>The command of a line, or null for a blank line or a comment (ADR-011: '#' starts one).</summary>
    public static Command? Parse(string file, int line, string text)
    {
        string trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#'))
        {
            return null;
        }
        string[] words = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return new Command(file, line, string.Join(' ', words), words[0], words[1..]);
    }
}
