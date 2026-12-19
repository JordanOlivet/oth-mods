using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;

namespace OthMods.MissingMembers;

/// <summary>A value on the evaluation stack: a type, a string, or neither (unknown).</summary>
internal sealed record StackValue(TypeReference? Type, string? Text)
{
    public static readonly StackValue Unknown = new(null, null);
}

/// <summary>
/// The reflection calls that name a game member, and what their constant arguments name: Harmony's AccessTools,
/// Type.GetType, and System.Type's own lookups (typeof(X).GetMethod("Name")).
/// </summary>
internal sealed class ReflectionTargets
{
    private const string AccessTools = "HarmonyLib.AccessTools";

    private static readonly Dictionary<string, ReferenceKind> AccessToolsLookups = new(StringComparer.Ordinal)
    {
        ["Method"] = ReferenceKind.Method,
        ["DeclaredMethod"] = ReferenceKind.Method,
        ["Constructor"] = ReferenceKind.Method,
        ["DeclaredConstructor"] = ReferenceKind.Method,
        ["Field"] = ReferenceKind.Field,
        ["DeclaredField"] = ReferenceKind.Field,
        ["Property"] = ReferenceKind.Property,
        ["DeclaredProperty"] = ReferenceKind.Property,
        ["PropertyGetter"] = ReferenceKind.Property,
        ["PropertySetter"] = ReferenceKind.Property,
        ["DeclaredPropertyGetter"] = ReferenceKind.Property,
        ["DeclaredPropertySetter"] = ReferenceKind.Property,
    };

    private static readonly Dictionary<string, ReferenceKind> TypeLookups = new(StringComparer.Ordinal)
    {
        ["GetMethod"] = ReferenceKind.Method,
        ["GetConstructor"] = ReferenceKind.Method,
        ["GetField"] = ReferenceKind.Field,
        ["GetProperty"] = ReferenceKind.Property,
    };

    private readonly TypeNames names;
    private readonly Func<string, bool> isGameType;
    private readonly Action<Reference> found;
    private readonly Action<string> notChecked;

    public ReflectionTargets(TypeNames names, Func<string, bool> isGameType, Action<Reference> found, Action<string> notChecked)
    {
        this.names = names;
        this.isGameType = isGameType;
        this.found = found;
        this.notChecked = notChecked;
    }

    /// <param name="arguments">The call's arguments in order, the target first for an instance method.</param>
    public void Recognize(MethodReference called, IReadOnlyList<StackValue> arguments, string location)
    {
        string declaring = called.DeclaringType.FullName;
        string name = called.Name;
        if (declaring == "System.Type")
        {
            if (!called.HasThis && name == "GetType" && arguments.Count > 0)
                TypeFromAssemblyQualifiedName(arguments[0], location);
            else if (called.HasThis && TypeLookups.TryGetValue(name, out ReferenceKind typeKind))
                TypeLookup(typeKind, name, arguments, location);
            return;
        }
        if (declaring != AccessTools)
            return;
        if (name == "TypeByName" && arguments.Count == 1)
            TypeByName(arguments[0], location);
        else if (AccessToolsLookups.TryGetValue(name, out ReferenceKind kind))
            AccessToolsLookup(kind, called, arguments, location);
    }

    private void AccessToolsLookup(ReferenceKind kind, MethodReference called, IReadOnlyList<StackValue> arguments, string location)
    {
        string api = $"AccessTools.{called.Name}";
        if (called.Parameters.Count == 0 || called.Parameters[0].ParameterType.FullName != "System.Type")
        {
            // AccessTools.Method("Type:Name") and the like: a form the game's mods have not been seen to use.
            notChecked($"{api}(\"{TextAt(arguments, 0) ?? "?"}\") in {location}");
            return;
        }
        string? member = called.Name.EndsWith("Constructor", StringComparison.Ordinal) ? ".ctor" : TextAt(arguments, 1);
        if (arguments[0].Type is null)
        {
            // Both unknown is a helper passing its own arguments on: nothing in it names a game member.
            if (member is not null)
                notChecked($"{api}(?, \"{member}\") in {location}");
            return;
        }
        Report(kind, arguments[0].Type!, member, api, location);
    }

    private void TypeLookup(ReferenceKind kind, string name, IReadOnlyList<StackValue> arguments, string location)
    {
        // Libraries reflect on the types they are given all the time: only a lookup on a typeof can name a game member.
        if (arguments[0].Type is null)
            return;
        string? member = name == "GetConstructor" ? ".ctor" : TextAt(arguments, 1);
        Report(kind, arguments[0].Type!, member, $"Type.{name}", location);
    }

    private void Report(ReferenceKind kind, TypeReference type, string? member, string api, string location)
    {
        GameTypeName? game = names.GameType(type);
        if (game is null)
            return;
        if (member is null)
            notChecked($"{api}({game.Name}, ?) in {location}");
        else
            found(new Reference(kind, game.Name, member, null, location) { Assembly = game.Assembly });
    }

    private static string? TextAt(IReadOnlyList<StackValue> arguments, int index) =>
        index < arguments.Count ? arguments[index].Text : null;

    private void TypeFromAssemblyQualifiedName(StackValue argument, string location)
    {
        if (argument.Text is null)
        {
            notChecked($"Type.GetType(?) in {location}");
            return;
        }
        // A generic name nests assembly-qualified arguments in brackets: splitting it at its commas would misread it.
        if (argument.Text.Contains('[', StringComparison.Ordinal))
        {
            notChecked($"Type.GetType(\"{argument.Text}\") in {location}");
            return;
        }
        // Without an assembly, Type.GetType looks in the calling assembly and the core library only.
        int comma = argument.Text.IndexOf(',', StringComparison.Ordinal);
        if (comma < 0)
            return;
        string assembly = argument.Text[(comma + 1)..].Split(',')[0].Trim();
        string? gameAssembly = names.Mapper.GameAssembly(assembly);
        if (gameAssembly is null)
            return;
        found(Reference.ToType(names.Mapper.TypeName(argument.Text[..comma].Trim()), gameAssembly, location));
    }

    private void TypeByName(StackValue argument, string location)
    {
        if (argument.Text is null)
        {
            notChecked($"AccessTools.TypeByName(?) in {location}");
            return;
        }
        string space = names.Mapper.Namespace(NameMapper.NamespaceOf(argument.Text));
        string typeName = names.Mapper.TypeName(argument.Text);
        // TypeByName searches every loaded assembly. A name outside the game's namespaces is another mod's type; in the
        // global namespace, shared by the game and many mods, an absent name may be either, so it is listed, not reported.
        if (space.Length == 0)
        {
            if (!isGameType(typeName))
                notChecked($"AccessTools.TypeByName(\"{argument.Text}\") in {location}: no game type of that name, another mod's or removed");
        }
        else if (names.Mapper.IsGameNamespace(space))
        {
            found(Reference.ToType(typeName, null, location));
        }
    }
}
