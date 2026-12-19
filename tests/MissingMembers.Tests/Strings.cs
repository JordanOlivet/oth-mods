namespace OthMods.MissingMembers.Tests;

/// <summary>Expected lists written inline: a params array, which the analyzers do not ask to hoist into a field.</summary>
internal static class Strings
{
    public static string[] Of(params string[] values) => values;
}
