using System;
using System.Collections.Generic;

namespace OthMods.MissingMembers;

/// <summary>
/// Maps the names a mod uses for game types onto the names of BepInEx's interop assemblies.
/// MelonLoader's generator prefixes game assemblies and namespaces with "Il2Cpp" (the global namespace becomes
/// "Il2Cpp", which maps back to "" like any other); BepInEx's does not, except for the runtime's own "Il2CppSystem",
/// which the game index then holds as is.
/// </summary>
internal sealed class NameMapper
{
    private const string Prefix = "Il2Cpp";

    private readonly IReadOnlySet<string> gameAssemblies;
    private readonly IReadOnlySet<string> gameNamespaces;

    public NameMapper(IReadOnlySet<string> gameAssemblies, IReadOnlySet<string> gameNamespaces)
    {
        this.gameAssemblies = gameAssemblies;
        this.gameNamespaces = gameNamespaces;
    }

    /// <summary>The interop assembly a mod's assembly reference names, or null when it is not a game assembly.</summary>
    public string? GameAssembly(string name)
    {
        if (gameAssemblies.Contains(name))
            return name;
        if (name.StartsWith(Prefix, StringComparison.Ordinal) && gameAssemblies.Contains(name[Prefix.Length..]))
            return name[Prefix.Length..];
        return null;
    }

    public string Namespace(string name)
    {
        if (gameNamespaces.Contains(name))
            return name;
        if (name.StartsWith(Prefix, StringComparison.Ordinal) && gameNamespaces.Contains(name[Prefix.Length..]))
            return name[Prefix.Length..];
        return name;
    }

    public bool IsGameNamespace(string name) => gameNamespaces.Contains(Namespace(name));

    /// <summary>
    /// A reflection type name ("Ns.Outer+Inner", no assembly part) in the form of the game index ("Ns.Outer/Inner"),
    /// with its namespace mapped.
    /// </summary>
    public string TypeName(string reflectionName)
    {
        string outer = reflectionName;
        string nested = "";
        int plus = reflectionName.IndexOf('+', StringComparison.Ordinal);
        if (plus >= 0)
        {
            outer = reflectionName[..plus];
            nested = reflectionName[plus..].Replace('+', '/');
        }
        int dot = outer.LastIndexOf('.');
        string space = dot < 0 ? "" : outer[..dot];
        string name = dot < 0 ? outer : outer[(dot + 1)..];
        return Join(Namespace(space), name) + nested;
    }

    public static string NamespaceOf(string reflectionName)
    {
        int plus = reflectionName.IndexOf('+', StringComparison.Ordinal);
        string outer = plus < 0 ? reflectionName : reflectionName[..plus];
        int dot = outer.LastIndexOf('.');
        return dot < 0 ? "" : outer[..dot];
    }

    public static string Join(string space, string name) => space.Length == 0 ? name : space + "." + name;
}
