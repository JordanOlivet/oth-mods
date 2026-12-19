using System.Globalization;
using System.Linq;
using Mono.Cecil;

namespace OthMods.MissingMembers;

/// <summary>Writes Cecil type references in the names of the game index, the mod's "Il2Cpp" names mapped.</summary>
internal sealed class TypeNames
{
    private readonly NameMapper mapper;

    public TypeNames(NameMapper mapper) => this.mapper = mapper;

    public NameMapper Mapper => mapper;

    /// <summary>A named game type's index name and interop assembly, or null when the type is not the game's.</summary>
    public GameTypeName? GameType(TypeReference type)
    {
        if (type is GenericInstanceType generic)
            type = generic.ElementType;
        if (type is TypeSpecification or GenericParameter)
            return null;
        string? assembly = mapper.GameAssembly(ScopeName(type));
        return assembly is null ? null : new GameTypeName(assembly, Format(type));
    }

    public string Format(TypeReference type) => type switch
    {
        ByReferenceType byReference => Format(byReference.ElementType) + "&",
        PointerType pointer => Format(pointer.ElementType) + "*",
        ArrayType array => Format(array.ElementType) + "[" + new string(',', array.Rank - 1) + "]",
        GenericInstanceType generic =>
            Format(generic.ElementType) + "<" + string.Join(",", generic.GenericArguments.Select(Format)) + ">",
        FunctionPointerType => "method*",
        // Modifiers (an "in" parameter's InAttribute), pinned and sentinel types do not change which member it is.
        TypeSpecification specification => Format(specification.ElementType),
        GenericParameter parameter =>
            (parameter.Type == GenericParameterType.Type ? "!" : "!!") + parameter.Position.ToString(CultureInfo.InvariantCulture),
        _ when type.DeclaringType is not null => Format(type.DeclaringType) + "/" + type.Name,
        _ => NameMapper.Join(mapper.Namespace(type.Namespace), type.Name),
    };

    /// <summary>The assembly a named type comes from, as the referencing module names it.</summary>
    public static string ScopeName(TypeReference type)
    {
        while (type.DeclaringType is not null)
            type = type.DeclaringType;
        return type.Scope switch
        {
            AssemblyNameReference assembly => assembly.Name,
            ModuleDefinition module => module.Assembly.Name.Name,
            _ => type.Scope.Name,
        };
    }
}
