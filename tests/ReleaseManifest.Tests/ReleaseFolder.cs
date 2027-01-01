using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace OthMods.ReleaseManifest.Tests;

/// <summary>A folder of files to publish in a temporary directory, its DLLs compiled from source.</summary>
internal sealed class ReleaseFolder : IDisposable
{
    private static readonly MetadataReference[] Framework = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(p => Path.GetFileName(p) is "System.Runtime.dll" or "System.Private.CoreLib.dll")
        .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
        .ToArray();

    public ReleaseFolder() => Directory.CreateDirectory(Root);

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "ReleaseManifest.Tests", Guid.NewGuid().ToString("N"));

    public Manifest Build(BepInExBuild? bepInEx = null) => ManifestBuilder.Build("Owner/mods", "v1.0.0", Root, bepInEx);

    public string Refusal() => Xunit.Assert.Throws<ReleaseException>(() => Build()).Message;

    public byte[] Add(string file, byte[] content)
    {
        File.WriteAllBytes(Path.Combine(Root, file), content);
        return content;
    }

    public byte[] AddZip(string file, params (string Path, byte[] Content)[] entries)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach ((string path, byte[] content) in entries)
            {
                using Stream entry = zip.CreateEntry(path).Open();
                entry.Write(content);
            }
        }
        return Add(file, stream.ToArray());
    }

    public static byte[] Plugin(string id, string name, string version, string? fileVersion = null, string assembly = "OTH.Horn") => Compile(assembly, $$"""
        [assembly: System.Reflection.AssemblyFileVersion("{{fileVersion ?? version + ".0"}}")]
        namespace BepInEx
        {
            public class BepInPlugin : System.Attribute { public BepInPlugin(string id, string name, string version) { } }
        }
        [BepInEx.BepInPlugin("{{id}}", "{{name}}", "{{version}}")]
        public class Plugin { }
        """);

    public static byte[] TwoPlugins() => Compile("OTH.Horn", """
        namespace BepInEx
        {
            public class BepInPlugin : System.Attribute { public BepInPlugin(string id, string name, string version) { } }
        }
        [BepInEx.BepInPlugin("a", "A", "0.1.0")]
        public class A { }
        [BepInEx.BepInPlugin("b", "B", "0.1.0")]
        public class B { }
        """);

    public static byte[] Library() => Compile("Library", "public class Library { }");

    public void Dispose() => Directory.Delete(Root, recursive: true);

    private static byte[] Compile(string assembly, string source)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            assembly,
            new[] { CSharpSyntaxTree.ParseText(source) },
            Framework,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        if (!result.Success)
            throw new InvalidOperationException("the fixture does not compile:\n" + string.Join("\n", result.Diagnostics));
        return stream.ToArray();
    }
}
