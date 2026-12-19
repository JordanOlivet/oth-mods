using System.IO;
using System.Linq;
using Xunit;

namespace OthMods.MissingMembers.Tests;

public sealed class InspectionTests : System.IDisposable
{
    private readonly GameFolder game = new();

    public void Dispose() => game.Dispose();

    [Fact]
    public void ReportsAMethodWhoseSignatureChangedWithWhatTheGameHasNow()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", """
            public class CarInfo { }
            public static class InventoryUtility { public static int GetAllMountedParts(CarInfo car) => 0; }
            """);
        game.Installed("Assembly-CSharp", """
            public class CarInfo { }
            public static class InventoryUtility { public static int GetAllMountedParts(CarInfo car, bool cosmetic) => 0; }
            """);
        game.Mod("public static class Stats { public static int Count() => InventoryUtility.GetAllMountedParts(new CarInfo()); }", built);

        Finding finding = Assert.Single(game.Result().Missing);

        Assert.Equal("method InventoryUtility.GetAllMountedParts(CarInfo) : System.Int32", finding.Description);
        Assert.Equal(Strings.Of("Stats.Count"), finding.Locations);
        Assert.Equal(Strings.Of("GetAllMountedParts(CarInfo, System.Boolean) : System.Int32"), finding.GameHasNow);
    }

    [Fact]
    public void FindsNothingWhenTheGameStillHasWhatTheModUses()
    {
        const string Game = """
            public class Base { public void Run() { } }
            public class Car : Base { public int Speed { get; set; } public class Wheel { } }
            public class Box<T> { public T Value; public void Put(T item) { } public void Fill(ref T item) { } }
            """;
        var built = game.BuiltAgainst("Assembly-CSharp", Game);
        game.Installed("Assembly-CSharp", Game);
        game.Mod("""
            public static class Use
            {
                public static void All()
                {
                    var car = new Car();
                    car.Run();
                    car.Speed = car.Speed + 1;
                    var box = new Box<Car.Wheel>();
                    box.Put(new Car.Wheel());
                    box.Fill(ref box.Value);
                }
            }
            """, built);

        ModResult result = game.Result();

        Assert.Empty(result.Missing);
        Assert.Empty(result.NotChecked);
    }

    [Fact]
    public void MapsMelonLoaderNamesOntoBepInExNames()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", """
            namespace Il2Cpp { public class Car { public void Drive() { } public void Gone() { } } }
            namespace Il2CppVehiclePhysics { public class Wheel { } }
            """);
        var funCore = game.BuiltAgainst("Il2CppFunCore", "namespace Il2CppFunCore.Managers { public class Manager { public void Gone() { } } }");
        game.Installed("Assembly-CSharp", """
            public class Car { public void Drive() { } }
            namespace VehiclePhysics { public class Wheel { } }
            """);
        game.Installed("FunCore", "namespace FunCore.Managers { public class Manager { } }");
        game.Mod("""
            public static class Use
            {
                public static object All()
                {
                    var car = new Il2Cpp.Car();
                    car.Drive();
                    car.Gone();
                    var manager = new Il2CppFunCore.Managers.Manager();
                    manager.Gone();
                    return new object[] { new Il2CppVehiclePhysics.Wheel(), manager };
                }
            }
            """, built, funCore);

        var missing = game.Result().Missing.Select(f => f.Description);

        Assert.Equal(Strings.Of("method Car.Gone() : System.Void", "method FunCore.Managers.Manager.Gone() : System.Void"), missing);
    }

    [Fact]
    public void ReportsTheMembersAMissingTypeHadAsThatType()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", "public class Old { public void A() { } public void B() { } }");
        game.Installed("Assembly-CSharp", "public class New { }");
        game.Mod("public static class Use { public static void Both() { var old = new Old(); old.A(); old.B(); } }", built);

        Finding finding = Assert.Single(game.Result().Missing);

        Assert.Equal("type Old in Assembly-CSharp", finding.Description);
        Assert.Equal(Strings.Of("Use.Both"), finding.Locations);
    }

    [Fact]
    public void ChecksTheTargetsOfHarmonyPatchAttributes()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", """
            public class LightsController { public void Start() { } public int Range { get; set; } public int Radius { get; set; } }
            """);
        game.Installed("Assembly-CSharp", "public class LightsController { public int Range { get; set; } }");
        var harmony = game.HarmonyLibrary();
        game.Mod("""
            using HarmonyLib;
            [HarmonyPatch(typeof(LightsController), "Start")]
            public static class StartPatch { public static void Prefix() { } }
            [HarmonyPatch(typeof(LightsController))]
            public static class RangePatch { [HarmonyPatch("Range", MethodType.Getter)] public static void Postfix() { } }
            [HarmonyPatch(typeof(LightsController), "Radius", MethodType.Getter)]
            public static class RadiusPatch { public static void Postfix() { } }
            """, built, harmony);

        var missing = game.Result().Missing.Select(f => (f.Description, string.Join(";", f.Locations)));

        Assert.Equal(new[]
        {
            ("method LightsController.Start (any overload)", "StartPatch"),
            ("property LightsController.Radius", "RadiusPatch"),
        }, missing);
    }

    [Fact]
    public void ChecksTheConstantsPassedToReflectionCalls()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", "public class MapView { public void Open() { } public int zoom; }");
        game.Installed("Assembly-CSharp", "public class MapView { public void Open() { } }");
        var harmony = game.HarmonyLibrary();
        game.Mod("""
            using System;
            using HarmonyLib;
            public static class Find
            {
                public static object Gone() => AccessTools.Method(typeof(MapView), "Close");
                public static object Present() => AccessTools.Method(typeof(MapView), "Open");
                public static object Zoom() => AccessTools.Field(typeof(MapView), "zoom");
                public static object Dynamic(Type type) => AccessTools.Method(type, "Open");
                public static object Either(bool open) => AccessTools.Method(typeof(MapView), open ? "Open" : "Close");
                public static object ByAssembly() => Type.GetType("Removed, Assembly-CSharp");
                public static object ByName() => AccessTools.TypeByName("MapView");
                public static object Own() => AccessTools.Method(typeof(Find), "Own");
                public static object Passed(Type type, string name) => AccessTools.Method(type, name);
            }
            """, built, harmony);

        ModResult result = game.Result();

        Assert.Equal(Strings.Of("field MapView.zoom", "method MapView.Close (any overload)", "type Removed in Assembly-CSharp"),
            result.Missing.Select(f => f.Description));
        Assert.Equal(Strings.Of("AccessTools.Method(?, \"Open\") in Find.Dynamic", "AccessTools.Method(MapView, ?) in Find.Either"),
            result.NotChecked);
    }

    [Fact]
    public void ScansPluginsAtAnyDepthAndModsButNoDisabledFile()
    {
        foreach (string file in Strings.Of("Mods/A.dll", "Mods/B.dll_disabled", "Mods/Sub/C.dll", "BepInEx/plugins/X/D.dll"))
        {
            string path = Path.Combine(game.Root, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "");
        }

        var found = Inspection.ModFiles(game.Root).Select(p => Path.GetRelativePath(game.Root, p).Replace('\\', '/'));

        Assert.Equal(Strings.Of("BepInEx/plugins/X/D.dll", "Mods/A.dll"), found);
    }

    [Fact]
    public void SkipsAFileThatIsNotAnAssemblyAndSaysSo()
    {
        game.Installed("Assembly-CSharp", "public class Car { }");
        File.WriteAllText(Path.Combine(game.Root, "Mods", "Mod.dll"), "not a portable executable");

        ModResult result = game.Result();

        Assert.NotNull(result.Error);
        Assert.Empty(result.Missing);
    }
}
