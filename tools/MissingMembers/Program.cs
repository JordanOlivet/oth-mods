using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OthMods.MissingMembers;

/// <summary>
/// Lists, for every mod DLL of an Over the Hill folder, the game types and members it uses that the installed game
/// no longer has. Exit code 0: nothing missing; 1: something is missing; 2: the folder cannot be checked.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("usage: MissingMembers <game folder>");
            return 2;
        }
        string game = Path.GetFullPath(args[0]);
        string interop = Inspection.InteropDirectory(game);
        if (!Directory.Exists(interop))
        {
            Console.Error.WriteLine($"MissingMembers: {interop} does not exist; launch the game once with BepInEx so it generates it.");
            return 2;
        }
        IReadOnlyList<ModResult> results;
        try
        {
            results = Inspection.Run(game);
        }
        catch (InvalidDataException error)
        {
            Console.Error.WriteLine($"MissingMembers: {error.Message}");
            return 2;
        }
        string assemblyCSharp = Path.Combine(interop, "Assembly-CSharp.dll");
        DateTime? interopDate = File.Exists(assemblyCSharp) ? File.GetLastWriteTime(assemblyCSharp) : null;
        Report.Write(Console.Out, game, interopDate, results);
        return results.Any(r => r.Missing.Count > 0) ? 1 : 0;
    }
}
