using System.Collections.Generic;

namespace OthMods.MissingMembers;

internal enum ReferenceKind
{
    Type,
    Method,
    Field,
    Property,
}

/// <summary>
/// A game type or member a mod uses, in the names of the game index.
/// <paramref name="ParameterTypes"/> is null when any overload will do (a method named by a string).
/// </summary>
internal sealed record Reference(
    ReferenceKind Kind,
    string TypeName,
    string? MemberName,
    IReadOnlyList<string>? ParameterTypes,
    string Location)
{
    /// <summary>The interop assembly the type must be in; null when any will do (a type looked up by name alone).</summary>
    public string? Assembly { get; init; }

    /// <summary>
    /// A method's return type or a field's type, compared because the runtime compares them when it binds a compiled
    /// reference; null when the reference comes from a name.
    /// </summary>
    public string? ValueType { get; init; }

    public static Reference ToType(string typeName, string? assembly, string location) =>
        new(ReferenceKind.Type, typeName, null, null, location) { Assembly = assembly };

    /// <summary>What is referenced, without where: two references with the same description are the same.</summary>
    public string Describe() => Kind switch
    {
        ReferenceKind.Type when Assembly is null => $"type {TypeName}",
        ReferenceKind.Type => $"type {TypeName} in {Assembly}",
        ReferenceKind.Method when ParameterTypes is null => $"method {TypeName}.{MemberName} (any overload)",
        ReferenceKind.Method => $"method {TypeName}.{GameIndex.Signature(MemberName!, ParameterTypes, ValueType)}",
        ReferenceKind.Field when ValueType is null => $"field {TypeName}.{MemberName}",
        ReferenceKind.Field => $"field {TypeName}.{MemberName} : {ValueType}",
        _ => $"property {TypeName}.{MemberName}",
    };
}
