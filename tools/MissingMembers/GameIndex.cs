using System;
using System.Collections.Generic;
using System.Linq;

namespace OthMods.MissingMembers;

/// <summary>
/// The types and members the installed game has, by the names <see cref="Reference"/> uses. Two assemblies can hold
/// types of the same name, so a type is found by its name and, when the reference gives one, its assembly.
/// </summary>
internal sealed class GameIndex
{
    // Bounds the walk up the base types; a real hierarchy is far shallower.
    private const int MaximumDepth = 64;

    private readonly Dictionary<string, List<GameType>> types = new();

    /// <summary>"Name(P1, P2)", followed by " : R" when the return type is known.</summary>
    public static string Signature(string name, IEnumerable<string> parameterTypes, string? returnType = null) =>
        $"{name}({string.Join(", ", parameterTypes)})" + (returnType is null ? "" : $" : {returnType}");

    public GameType AddType(string assembly, string name, GameTypeName? baseType)
    {
        var type = new GameType(assembly, baseType);
        if (!types.TryGetValue(name, out List<GameType>? named))
        {
            named = new List<GameType>();
            types[name] = named;
        }
        named.Add(type);
        return type;
    }

    public bool HasType(string name, string? assembly) => Find(name, assembly) is not null;

    /// <summary>The assemblies that have a type of that name.</summary>
    public IReadOnlyList<string> AssembliesOf(string name) =>
        types.TryGetValue(name, out List<GameType>? named) ? named.Select(t => t.Assembly).ToList() : Array.Empty<string>();

    public bool Has(Reference reference)
    {
        if (reference.Kind == ReferenceKind.Type)
            return HasType(reference.TypeName, reference.Assembly);
        string member = reference.MemberName!;
        IEnumerable<GameType> hierarchy = Hierarchy(reference.TypeName, reference.Assembly, IsInherited(member));
        return reference.Kind switch
        {
            ReferenceKind.Method when reference.ParameterTypes is null => hierarchy.Any(t => t.MethodNames.Contains(member)),
            ReferenceKind.Method when reference.ValueType is null =>
                hierarchy.Any(t => t.MethodsByParameters.Contains(Signature(member, reference.ParameterTypes))),
            ReferenceKind.Method =>
                hierarchy.Any(t => t.Methods.Contains(Signature(member, reference.ParameterTypes, reference.ValueType))),
            ReferenceKind.Field when reference.ValueType is null => hierarchy.Any(t => t.FieldNames.Contains(member)),
            ReferenceKind.Field => hierarchy.Any(t => t.Fields.Contains($"{member} : {reference.ValueType}")),
            _ => hierarchy.Any(t => t.Properties.Contains(member)),
        };
    }

    /// <summary>The signatures of the methods of that name the type and its base types have now.</summary>
    public IReadOnlyList<string> MethodsNamed(string typeName, string? assembly, string name) =>
        Hierarchy(typeName, assembly, IsInherited(name))
            .SelectMany(t => t.Methods)
            .Where(signature => signature.StartsWith(name + "(", StringComparison.Ordinal))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

    // Constructors are not inherited: a base type's constructor does not stand for a removed one.
    private static bool IsInherited(string member) => member is not (".ctor" or ".cctor");

    private GameType? Find(string name, string? assembly) =>
        types.TryGetValue(name, out List<GameType>? named)
            ? named.FirstOrDefault(t => assembly is null || t.Assembly == assembly)
            : null;

    private IEnumerable<GameType> Hierarchy(string typeName, string? assembly, bool inherited)
    {
        GameType? type = Find(typeName, assembly);
        for (int depth = 0; depth < MaximumDepth && type is not null; depth++)
        {
            yield return type;
            if (!inherited || type.BaseType is null)
                yield break;
            type = Find(type.BaseType.Name, type.BaseType.Assembly);
        }
    }
}

/// <summary>A game type's name and the interop assembly it is in.</summary>
internal sealed record GameTypeName(string Assembly, string Name);

internal sealed class GameType
{
    public GameType(string assembly, GameTypeName? baseType)
    {
        Assembly = assembly;
        BaseType = baseType;
    }

    public string Assembly { get; }

    /// <summary>The base type when it is a game type; null for one outside the game (Il2CppInterop's object base).</summary>
    public GameTypeName? BaseType { get; }

    /// <summary>Method signatures with their return type, as <see cref="GameIndex.Signature"/> writes them.</summary>
    public HashSet<string> Methods { get; } = new();

    /// <summary>The same signatures without their return type, for a reference that gives parameter types only.</summary>
    public HashSet<string> MethodsByParameters { get; } = new();

    public HashSet<string> MethodNames { get; } = new();

    /// <summary>"name : type".</summary>
    public HashSet<string> Fields { get; } = new();

    public HashSet<string> FieldNames { get; } = new();

    public HashSet<string> Properties { get; } = new();

    public void AddMethod(string name, IReadOnlyList<string> parameterTypes, string returnType)
    {
        Methods.Add(GameIndex.Signature(name, parameterTypes, returnType));
        MethodsByParameters.Add(GameIndex.Signature(name, parameterTypes));
        MethodNames.Add(name);
    }

    public void AddField(string name, string type)
    {
        Fields.Add($"{name} : {type}");
        FieldNames.Add(name);
    }
}
