using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace OthMods.MissingMembers.Tests;

/// <summary>
/// A game folder in a temporary directory, its assemblies compiled from source: the game as a mod was built against,
/// the game as installed (BepInEx/interop), a stand-in for Harmony and the mods.
/// </summary>
internal sealed class GameFolder : IDisposable
{
    public const string Harmony = """
        using System;
        using System.Reflection;
        namespace HarmonyLib
        {
            public enum MethodType { Normal, Getter, Setter, Constructor, StaticConstructor, Enumerator, Async }
            [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
            public class HarmonyPatch : Attribute
            {
                public HarmonyPatch(Type declaringType) { }
                public HarmonyPatch(Type declaringType, string methodName) { }
                public HarmonyPatch(Type declaringType, string methodName, MethodType methodType) { }
                public HarmonyPatch(string methodName, MethodType methodType) { }
            }
            public static class AccessTools
            {
                public static MethodInfo Method(Type type, string name, Type[] parameters = null, Type[] generics = null) => null;
                public static FieldInfo Field(Type type, string name) => null;
                public static Type TypeByName(string name) => null;
            }
        }
        """;

    private static readonly MetadataReference[] Framework = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(p => Path.GetFileName(p) is "System.Runtime.dll" or "System.Private.CoreLib.dll")
        .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
        .ToArray();

    public GameFolder()
    {
        Root = Path.Combine(Path.GetTempPath(), "MissingMembers.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(Root, "BepInEx", "interop"));
        Directory.CreateDirectory(Path.Combine(Root, "BepInEx", "core"));
        Directory.CreateDirectory(Path.Combine(Root, "BepInEx", "plugins"));
        Directory.CreateDirectory(Path.Combine(Root, "Mods"));
    }

    public string Root { get; }

    /// <summary>A game assembly as installed now.</summary>
    public MetadataReference Installed(string assembly, string source) =>
        Compile(Path.Combine(Root, "BepInEx", "interop"), assembly, source);

    /// <summary>A game assembly as a mod was built against, kept out of the game folder.</summary>
    public MetadataReference BuiltAgainst(string assembly, string source) =>
        Compile(Path.Combine(Root, "build", assembly), assembly, source);

    public MetadataReference HarmonyLibrary() => Compile(Path.Combine(Root, "BepInEx", "core"), "0Harmony", Harmony);

    public void Mod(string source, params MetadataReference[] references) =>
        Compile(Path.Combine(Root, "Mods"), "Mod", source, references);

    public ModResult Result() => Inspection.Run(Root).Single(r => r.Path == "Mods/Mod.dll");

    public void Dispose() => Directory.Delete(Root, recursive: true);

    private static PortableExecutableReference Compile(string directory, string assembly, string source, params MetadataReference[] references)
    {
        Directory.CreateDirectory(directory);
        CSharpCompilation compilation = CSharpCompilation.Create(
            assembly,
            new[] { CSharpSyntaxTree.ParseText(source) },
            Framework.Concat(references),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        string path = Path.Combine(directory, assembly + ".dll");
        using (FileStream file = File.Create(path))
        {
            var result = compilation.Emit(file);
            IEnumerable<Diagnostic> errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error);
            if (!result.Success)
                throw new InvalidOperationException($"{assembly} does not compile:\n" + string.Join("\n", errors));
        }
        return MetadataReference.CreateFromFile(path);
    }
}
