using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace OthMods.MissingMembers;

internal static class Report
{
    // Enough places to find the code; the rest only repeat it.
    private const int ShownLocations = 3;

    /// <param name="interopDate">When BepInEx last regenerated Assembly-CSharp's interop, or null when it is absent.</param>
    public static void Write(TextWriter output, string gameDirectory, DateTime? interopDate, IReadOnlyList<ModResult> results)
    {
        output.WriteLine($"Game: {gameDirectory}");
        output.WriteLine(interopDate is null
            ? "Interop: BepInEx/interop/Assembly-CSharp.dll is absent"
            : "Interop: BepInEx/interop/Assembly-CSharp.dll of "
              + interopDate.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
              + " (BepInEx regenerates it at the first launch after a game update)");
        foreach (ModResult result in results)
        {
            output.WriteLine();
            WriteMod(output, result);
        }
        int broken = results.Count(r => r.Missing.Count > 0);
        int members = results.Sum(r => r.Missing.Count);
        output.WriteLine();
        output.WriteLine($"Summary: {broken} of {results.Count} DLLs use {members} game types or members the game no longer has.");
    }

    private static void WriteMod(TextWriter output, ModResult result)
    {
        if (result.Error is not null)
        {
            output.WriteLine($"{result.Path}: skipped, {result.Error}");
            return;
        }
        output.WriteLine(result.Missing.Count == 0
            ? $"{result.Path}: nothing missing"
            : $"{result.Path}: {result.Missing.Count} missing");
        foreach (Finding finding in result.Missing)
        {
            output.WriteLine($"  missing {finding.Description}");
            string more = finding.Locations.Count > ShownLocations ? $" and {finding.Locations.Count - ShownLocations} more" : "";
            output.WriteLine($"    used in {string.Join(", ", finding.Locations.Take(ShownLocations))}{more}");
            foreach (string signature in finding.GameHasNow)
                output.WriteLine($"    the game has {signature}");
        }
        foreach (string call in result.NotChecked)
            output.WriteLine($"  not checked: {call}");
    }
}
