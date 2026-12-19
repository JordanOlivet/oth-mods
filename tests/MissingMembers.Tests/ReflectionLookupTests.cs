using System.IO;
using System.Linq;
using Xunit;

namespace OthMods.MissingMembers.Tests;

public sealed class ReflectionLookupTests : System.IDisposable
{
    private readonly GameFolder game = new();

    public void Dispose() => game.Dispose();

    [Fact]
    public void ChecksTheNamesPassedToSystemTypeLookups()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", "public class MapView { public void Open() { } public int zoom; }");
        game.Installed("Assembly-CSharp", "public class MapView { public void Open() { } }");
        game.Mod("""
            using System;
            public static class Find
            {
                public static object Gone() => typeof(MapView).GetMethod("Close");
                public static object Present() => typeof(MapView).GetMethod("Open");
                public static object Zoom() => typeof(MapView).GetField("zoom");
                public static object Passed(Type type) => type.GetMethod("Anything");
            }
            """, built);

        ModResult result = game.Result();

        Assert.Equal(Strings.Of("field MapView.zoom", "method MapView.Close (any overload)"), result.Missing.Select(f => f.Description));
        Assert.Empty(result.NotChecked);
    }

    [Fact]
    public void ListsATypeByNameTheGameDoesNotHaveInsteadOfReportingIt()
    {
        game.Installed("Assembly-CSharp", "public class MapView { }");
        var harmony = game.HarmonyLibrary();
        game.Mod("""
            using HarmonyLib;
            public static class Probe
            {
                public static bool OtherMod() => AccessTools.TypeByName("SomeOtherModClass") != null;
                public static bool Game() => AccessTools.TypeByName("MapView") != null;
            }
            """, harmony);

        ModResult result = game.Result();

        Assert.Empty(result.Missing);
        Assert.Equal(
            Strings.Of("AccessTools.TypeByName(\"SomeOtherModClass\") in Probe.OtherMod: no game type of that name, another mod's or removed"),
            result.NotChecked);
    }

    [Fact]
    public void ListsAGenericTypeNameInsteadOfSplittingIt()
    {
        game.Installed("Assembly-CSharp", "public class MapView { }");
        game.Mod("""
            public static class Find
            {
                public static object Box() => System.Type.GetType("Box`1[[MapView, Assembly-CSharp]], Assembly-CSharp");
            }
            """);

        ModResult result = game.Result();

        Assert.Empty(result.Missing);
        Assert.Equal(Strings.Of("Type.GetType(\"Box`1[[MapView, Assembly-CSharp]], Assembly-CSharp\") in Find.Box"), result.NotChecked);
    }

    [Fact]
    public void RefusesAnInteropAssemblyItCannotRead()
    {
        File.WriteAllText(Path.Combine(game.Root, "BepInEx", "interop", "Broken.dll"), "not a portable executable");

        var error = Assert.Throws<InvalidDataException>(() => Inspection.Run(game.Root));

        Assert.Contains("Broken.dll", error.Message, System.StringComparison.Ordinal);
    }
}
